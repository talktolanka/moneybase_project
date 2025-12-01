using Mb.Chat.Domain.Assignment;
using Mb.Chat.Domain.Chats;
using Mb.Chat.Worker.Consumers;
using Mb.Chat.Worker.Services;

namespace Mb.Chat.Worker
{
    // this is the background thing that keeps watching new chat requests
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _log;
        private readonly ChatRequestConsumer _consumer;
        private readonly IChatSessionStore _sessions;
        private readonly IChatQueueStore _queue;
        private readonly ChatAssignmentEngine _engine;

        public Worker(
            ILogger<Worker> log,
            ChatRequestConsumer consumer,
            IChatSessionStore sessions,
            IChatQueueStore queue)
        {
            _log = log;
            _consumer = consumer;
            _sessions = sessions;
            _queue = queue;
            _engine = new ChatAssignmentEngine(); // i just create it here
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _log.LogInformation("worker started for chat assigning..");

            // whenever RabbitMQ sends something, this handler triggers
            _consumer.OnMessage += async (id) =>
            {
                try
                {
                    _log.LogInformation("got new chat request: {id}", id);

                    // push new session into waiting queue
                    await _queue.EnqueueAsync(id, stoppingToken);

                    // get first item (fifo)
                    var nextId = await _queue.DequeueAsync(stoppingToken);
                    if (nextId == null)
                        return;

                    var session = await _sessions.GetAsync(nextId, stoppingToken);
                    if (session == null)
                        return;

                    var qLen = await _queue.GetLengthAsync(stoppingToken);

                    // assignment logic
                    var (ok, agentId, usedOverflow) = _engine.AssignChat(session, (int)qLen);

                    if (!ok)
                    {
                        session.Status = ChatStatus.Rejected;
                        _log.LogInformation("session {id} rejected (queue len {len})", session.Id, qLen);
                    }
                    else
                    {
                        session.Status = ChatStatus.Assigned;
                        session.AssignedAgentId = agentId;

                        _log.LogInformation(
                            "session {id} assigned to {ag} ({from})",
                            session.Id,
                            agentId,
                            usedOverflow ? "overflow" : "main-team"
                        );
                    }

                    await _sessions.SaveAsync(session, stoppingToken);
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "error while handling new chat request");
                }
            };

            _consumer.Start();

            // extra loop to check inactive chats (basically no polling)
            _ = Task.Run(async () =>
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var all = await _sessions.GetAllAsync(stoppingToken);
                        var now = DateTime.UtcNow;

                        foreach (var s in all)
                        {
                            // only assigned chats matter
                            if (s.Status != ChatStatus.Assigned)
                                continue;

                            var idle = now - s.LastPollAtUtc;

                            // here i use 3 seconds, not sure if correct but fine for demo
                            if (idle.TotalSeconds <= 3)
                                continue;

                            // mark session inactive
                            s.Status = ChatStatus.Inactive;
                            _engine.ReleaseAgent(s.AssignedAgentId!);

                            await _sessions.SaveAsync(s, stoppingToken);

                            _log.LogInformation("session {id} inactive (no poll)", s.Id);

                            // now try to give slot to someone in queue
                            await TryAssignNext(stoppingToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _log.LogError(ex, "inactive monitor issue");
                    }

                    await Task.Delay(1000, stoppingToken);
                }
            });

            return Task.CompletedTask;
        }

        private async Task TryAssignNext(CancellationToken ct)
        {
            var next = await _queue.DequeueAsync(ct);
            if (next == null)
                return;

            var session = await _sessions.GetAsync(next, ct);
            if (session == null)
                return;

            var qLen = await _queue.GetLengthAsync(ct);

            var (ok, agentId, _) = _engine.AssignChat(session, (int)qLen);

            if (!ok)
            {
                session.Status = ChatStatus.Rejected;
                _log.LogInformation("queue session {id} rejected", session.Id);
            }
            else
            {
                session.Status = ChatStatus.Assigned;
                session.AssignedAgentId = agentId;

                _log.LogInformation("queue session {id} assigned to {ag}", session.Id, agentId);
            }

            await _sessions.SaveAsync(session, ct);
        }
    }
}
