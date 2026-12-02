using System.ComponentModel.DataAnnotations;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums
{
    [Authorize(Roles = ApplicationRoles.Admin)]
    public class CreateForum(
        ForumService forumService,
        ILogger<CreateForum> logger) : PageModel
    {
        [BindProperty]
        public ForumInput Input { get; set; } = new();

        public class ForumInput
        {
            [Required]
            [MaxLength(100)]
            public string Name { get; set; } = string.Empty;

            [MaxLength(500)]
            public string? Description { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var forum = new Forum
            {
                Name = Input.Name,
                Description = Input.Description ?? string.Empty
            };

            await forumService.AddAsync(forum);

            logger.LogInformation("Forum {forumId} created by {user}",
                forum.Id,
                User.Identity?.Name);

            return RedirectToPage("/Forums/Details", new { id = forum.Id });
        }
    }
}
