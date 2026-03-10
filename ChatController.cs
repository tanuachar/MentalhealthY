using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MentalHealthSupportSystem.Data;
using MentalHealthSupportSystem.Models.Entities;

namespace MentalHealthSupportSystem.Controllers
{
    public class ChatController : Controller
    {
        private readonly MentalHealthDbContext _context;
        
        public ChatController(MentalHealthDbContext context)
        {
            _context = context;
        }
        
        public async Task<IActionResult> CrisisChat()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");
                
            var messages = await _context.ChatMessages
                .Where(m => m.UserId == userId.Value)
                .OrderBy(m => m.MessageTime)
                .ToListAsync();
                
            return View(messages);
        }
        
        [HttpPost]
        public async Task<IActionResult> SendMessage(string message, bool isUrgent = false)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, error = "Not logged in" });
                
            if (string.IsNullOrWhiteSpace(message))
                return Json(new { success = false, error = "Message cannot be empty" });
                
            var chatMessage = new ChatMessage
            {
                UserId = userId.Value,
                Message = message,
                IsUrgent = isUrgent,
                Response = GetAutoResponse(message, isUrgent),
                MessageTime = DateTime.Now
            };
            
            _context.ChatMessages.Add(chatMessage);
            await _context.SaveChangesAsync();
            
            return Json(new { 
                success = true, 
                messageId = chatMessage.MessageId,
                response = chatMessage.Response,
                time = chatMessage.MessageTime.ToString("HH:mm")
            });
        }
        
        private string GetAutoResponse(string message, bool isUrgent)
        {
            if (isUrgent || ContainsCrisisWords(message))
            {
                return "I understand you're going through a difficult time. Please consider reaching out to these crisis resources immediately:\n\n" +
                       "📞 National Suicide Prevention Lifeline: 988\n" +
                       "💬 Crisis Text Line: Text HOME to 741741\n\n" +
                       "A mental health professional will also be in touch with you shortly. You're not alone.";
            }
            
            var responses = new[]
            {
                "Thank you for sharing. It's brave to reach out when you're struggling. How are you feeling right now?",
                "I hear you. It's important to acknowledge these feelings. What's been the most challenging part of your day?",
                "You've taken an important step by talking about this. Have you tried any coping strategies recently?",
                "I appreciate you trusting us with your feelings. Remember, it's okay to not be okay sometimes.",
                "Your feelings are valid. Would you like some suggestions for immediate coping techniques?",
                "Thank you for being open about your experience. Have you considered speaking with a counselor about this?"
            };
            
            return responses[new Random().Next(responses.Length)];
        }
        
        private bool ContainsCrisisWords(string message)
        {
            var crisisWords = new[] { "suicide", "kill myself", "end it all", "can't go on", "want to die", "hurt myself" };
            return crisisWords.Any(word => message.ToLower().Contains(word));
        }
    }
}
