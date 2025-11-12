using App.Services;
using System.Windows.Input;

namespace App.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly AuthService _authService;
        private string _username = string.Empty;
        private string _password = string.Empty;
        public string Username
        {
            get => _username;
            set
            {
                if (SetProperty(ref _username, value))
                {
                    ((Command)LoginCommand).ChangeCanExecute();
                }
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value))
                {
                    ((Command)LoginCommand).ChangeCanExecute();
                }
            }
        }

        public ICommand LoginCommand { get; }

        public LoginViewModel(AuthService authService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));

            LoginCommand = new Command(
                async () => await ExecuteLoginCommand(),
                () => !IsBusy && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password));
        }

        private async Task ExecuteLoginCommand()
        {
            await ExecuteSafeAsync(async () =>
            {
                if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
                {
                    ErrorMessage = "Nome de usuário e senha são obrigatórios";
                    return;
                }

                var result = await _authService.LoginAsync(Username, Password);

                if (result)
                {
                    // Navegação para a página principal após login bem-sucedido
                    await Shell.Current.GoToAsync("//main");
                }
                else
                {
                    ErrorMessage = "Nome de usuário ou senha incorretos";
                }
            });
        }
    }
}
