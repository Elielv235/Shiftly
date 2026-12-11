using System;
using System.Collections.Concurrent;
using System.Linq;

namespace Shiftly.Server.Services
{
    public class TokenService
    {
        private readonly ConcurrentDictionary<string, int> _activeTokens = new();

        public string CreateToken(int userId)
        {
            var existingKeys = _activeTokens.Where(p => p.Value == userId).Select(p => p.Key).ToList();
            foreach (var key in existingKeys)
            {
                _activeTokens.TryRemove(key, out _);
            }

            string token = Guid.NewGuid().ToString("N");
            _activeTokens[token] = userId;
            return token;
        }

        public bool TryGetUserId(string token, out int userId)
        {
            return _activeTokens.TryGetValue(token, out userId);
        }

        public void RevokeToken(string token)
        {
            _activeTokens.TryRemove(token, out _);
        }
    }
}
