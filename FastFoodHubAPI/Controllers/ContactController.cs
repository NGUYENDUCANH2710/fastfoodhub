using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;

namespace FastFoodHubAPI.Controllers
{
    [ApiController]
    [Route("api/contact")]
    public class ContactController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public ContactController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> SubmitContact([FromBody] ContactSubmitDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var contact = new Contact
                {
                    Name = request.Name,
                    Email = request.Email,
                    Subject = request.Subject,
                    Message = request.Message,
                    CreateDate = DateTime.Now
                };

                _context.Contacts.Add(contact);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Gửi tin nhắn liên hệ thành công! Chúng tôi sẽ phản hồi bạn sớm nhất." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while submitting contact query.", error = ex.Message });
            }
        }
    }
}
