using SQLite;
using System.IO;
using App.Models;

namespace App.Database
{
    public class DatabaseContext
    {
        private readonly SQLiteAsyncConnection _database;
        private static DatabaseContext? _instance;

        public static DatabaseContext Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new DatabaseContext();
                }
                return _instance;
            }
        }

        private DatabaseContext()
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "app.db");
            _database = new SQLiteAsyncConnection(dbPath);
            _database.CreateTableAsync<User>().Wait();
            _database.CreateTableAsync<NFCe>().Wait();
            _database.CreateTableAsync<NFCeItem>().Wait();
        }

        // Métodos para usuários
        public Task<List<User>> GetUsersAsync()
        {
            return _database.Table<User>().ToListAsync();
        }

        public Task<User> GetUserAsync(string username)
        {
            return _database.Table<User>().Where(u => u.Username == username).FirstOrDefaultAsync();
        }

        public Task<int> SaveUserAsync(User user)
        {
            if (!string.IsNullOrEmpty(user.Id))
            {
                return _database.UpdateAsync(user);
            }
            else
            {
                return _database.InsertAsync(user);
            }
        }

        public Task<int> DeleteUserAsync(User user)
        {
            return _database.DeleteAsync(user);
        }

        // Métodos para NFCe
        public Task<List<NFCe>> GetNFCesAsync()
        {
            return _database.Table<NFCe>().ToListAsync();
        }

        public Task<NFCe> GetNFCeAsync(string id)
        {
            return _database.Table<NFCe>().Where(n => n.Id == id).FirstOrDefaultAsync();
        }

        public Task<int> SaveNFCeAsync(NFCe nfce)
        {
            return _database.InsertOrReplaceAsync(nfce);
        }

        public Task<int> DeleteNFCeAsync(NFCe nfce)
        {
            return _database.DeleteAsync(nfce);
        }

        // Métodos para NFCeItem
        public Task<List<NFCeItem>> GetNFCeItemsAsync(string nfceId)
        {
            return _database.Table<NFCeItem>().Where(i => i.NFCeId == nfceId).ToListAsync();
        }

        //public Task<int> SaveNFCeItemAsync(NFCeItem item)
        //{
        //    if (item.Id != 0)
        //    {
        //        return _database.UpdateAsync(item);
        //    }
        //    else
        //    {
        //        return _database.InsertAsync(item);
        //    }
        //}

        public Task<int> SaveNFCeItemsAsync(List<NFCeItem> items)
        {
            return _database.InsertAllAsync(items);
        }

        // Método para inicializar o banco de dados com um usuário padrão
        public async Task InitializeDefaultUserAsync()
        {
            var users = await GetUsersAsync();
            if (users.Count == 0)
            {
                var defaultUser = new User
                {
                    Username = "admin",
                    Password = "admin123", // Em produção, use hash de senha
                    Name = "Administrador"
                };
                await SaveUserAsync(defaultUser);
            }
        }
    }
}