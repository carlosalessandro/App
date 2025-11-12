using App.Database;
using App.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace App.Services
{
    public class AuthService
    {
        private readonly AppDbContext _dbContext;
        private User? _currentUser;

        public AuthService(AppDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public Task<bool> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return Task.FromResult(false);

            try
            {
                //var user = await _dbContext
                //    .FirstOrDefaultAsync(u => u.username == username);

                //if (user != null && user.Password == password) // Em produção, use verificação de hash
                //{
                //    _currentUser = user;
                //    return true;
                //}
                return Task.FromResult(false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao fazer login: {ex.Message}");
                return Task.FromResult(false);
            }
        }

        public async Task<bool> ChangePasswordAsync(string newPassword)
        {
            if (_currentUser == null)
                return false;

            if (string.IsNullOrWhiteSpace(newPassword))
                return false;

            try
            {
                _currentUser.Password = newPassword; // Em produção, use hash de senha
               // _dbContext.Users.Update(_currentUser);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao alterar senha: {ex.Message}");
                return false;
            }
        }

        public void Logout()
        {
            _currentUser = null;
        }

        public User? GetCurrentUser()
        {
            return _currentUser;
        }

        public bool IsAuthenticated()
        {
            return _currentUser != null;
        }
    }
}
