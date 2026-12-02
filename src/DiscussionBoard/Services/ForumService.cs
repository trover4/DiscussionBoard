using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DiscussionBoard.Services;

public class ForumService(
    ApplicationDbContext context,
    ILogger<ForumService> logger)
{
    public ForumService(ApplicationDbContext context) : this(context, NullLogger<ForumService>.Instance)
    {

    }

    /// <summary>
    /// Retrieves the forums, excluding soft-deleted records.
    /// </summary>
    /// <returns>All active forums.</returns>
    public async Task<List<Forum>> GetAllAsync()
    {
        return await context.Forums
            .AsQueryable()
            .Where(f => !f.IsDeleted)
            .ToListAsync();
    }

    /// <summary>
    /// Adds a new forum and saves it to the database.
    /// </summary>
    /// <param name="forum">The forum to create.</param>
    /// <returns>The newly created forum.</returns>
    public async Task<Forum> AddAsync(Forum forum)
    {
        try
        {
            context.Forums.Add(forum);
            await context.SaveChangesAsync();

            return forum;
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "The forum creation failed.");
            throw;
        }
    }

}
