using Mb.Chat.Api.Services;
using Mb.Chat.Domain.Chats;
using Microsoft.AspNetCore.Mvc;

namespace Mb.Chat.Api.Controllers
{
    [ApiController]
    [Route("mb-chat")]
    public sealed class MbChatController : ControllerBase
    {
        private readonly IChatQueuePublisher _pub;   // publish to queue
        private readonly IChatSessionStore _store;   // redis stuff

        public MbChatController(IChatQueuePublisher pub, IChatSessionStore store)
        {
            _pub = pub;
            _store = store;
        }

        [HttpPost("start")]
        public async Task<IActionResult> StartChat()
        {
            // making new session, kind of basic
            var s = new ChatSession
            {
                Id = Guid.NewGuid().ToString("N"),
                Status = ChatStatus.Waiting,
                CreatedAtUtc = DateTime.UtcNow,
                LastPollAtUtc = DateTime.UtcNow
            };

            await _store.SaveAsync(s);
            await _pub.PublishAsync(s.Id); // send to worker

            return Ok(new { sessionId = s.Id });
        }

        [HttpGet("{id}/status")]
        public async Task<IActionResult> GetStatus(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return BadRequest("bad id"); // short msg, not fancy

            var s = await _store.GetAsync(id);
            if (s == null)
                return NotFound(); // nothing found, just return it

            // update last poll so worker dont mark inactive too fast
            s.LastPollAtUtc = DateTime.UtcNow;
            await _store.SaveAsync(s);

            return Ok(new
            {
                s.Id,
                s.Status,
                s.AssignedAgentId
            });
        }
    }
}
