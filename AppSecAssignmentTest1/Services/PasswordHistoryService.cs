using AppSecAssignmentTest1.Model;
using AppSecAssignmentTest1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppSecAssignmentTest1.Services
{
    public class PasswordHistoryService
    {
        private readonly AuthDbContext _db;
        private readonly IPasswordHasher<IdentityUser> _passwordHasher;

        public PasswordHistoryService(AuthDbContext db, IPasswordHasher<IdentityUser> passwordHasher)
        {
            _db = db;
            _passwordHasher = passwordHasher;
        }

        // Add the current user.PasswordHash to history (call after password is set)
        public async Task AddPasswordToHistoryAsync(IdentityUser user)
        {
            if (user == null) return;

            var hash = user.PasswordHash;
            if (string.IsNullOrEmpty(hash)) return;

            var entry = new PasswordHistory
            {
                UserId = user.Id,
                PasswordHash = hash,
                CreatedAt = DateTime.UtcNow
            };

            _db.PasswordHistories.Add(entry);
            await _db.SaveChangesAsync();
        }

        // Check whether newPassword matches any of the last `historyCount` password entries.
        public async Task<bool> IsPasswordReusedAsync(IdentityUser user, string newPassword, int historyCount = 2)
        {
            if (user == null) return false;
            if (string.IsNullOrEmpty(newPassword)) return false;

            var histories = await _db.PasswordHistories
                .Where(h => h.UserId == user.Id)
                .OrderByDescending(h => h.CreatedAt)
                .Take(historyCount)
                .ToListAsync();

            foreach (var hist in histories)
            {
                var verify = _passwordHasher.VerifyHashedPassword(user, hist.PasswordHash, newPassword);
                if (verify != PasswordVerificationResult.Failed)
                {
                    // matches a previous password
                    return true;
                }
            }

            return false;
        }

        // Optional: prune history older than some number of entries
        public async Task PruneHistoryAsync(string userId, int keepLatest = 10)
        {
            var old = await _db.PasswordHistories
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.CreatedAt)
                .Skip(keepLatest)
                .ToListAsync();

            if (old.Any())
            {
                _db.PasswordHistories.RemoveRange(old);
                await _db.SaveChangesAsync();
            }
        }
    }
}