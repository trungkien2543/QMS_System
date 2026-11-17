using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services;

namespace QMS_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TicketController : ControllerBase
    {

        private CallSoundSvc callSoundSvc;

        public TicketController(CallSoundSvc callSoundSvc)
        {
            this.callSoundSvc = callSoundSvc;
        }


        [HttpGet("call-sound/{ticketNumber}/{counterCode}")]
        public IActionResult GetCallSound(string ticketNumber, string counterCode)
        {
            try { return Ok(callSoundSvc.BuildCallSound(ticketNumber, counterCode)); }
            catch (FileNotFoundException ex) { return NotFound(ex.Message); }
        }
    }
}
