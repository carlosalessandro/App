using App.Services;
using App.Models;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace App.ViewModels
{
    public class SettingsViewModel : INotifyPropertyChanged
    {
        private readonly AuthService _authService;
        private string _currentUser = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _isBusy;
        private string _newPassword = string.Empty;
        private string _confirmPassword = string.Empty;

        public string CurrentUser
        {
            get => _currentUser;
            set
            {
                if (_currentUser != value)
                {
                    _currentUser = value;
                    OnPropertyChanged();
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (_statusMessage != value)
                {
                    _statusMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    OnPropertyChanged();
                    ((Command)ChangePasswordCommand).ChangeCanExecute();
                }
            }
        }

        public string NewPassword
        {
            get => _newPassword;
            set
            {
                if (_newPassword != value)
                {
                    _newPassword = value;
                    OnPropertyChanged();
                    ((Command)ChangePasswordCommand).ChangeCanExecute();
                }
            }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set
            {
                if (_confirmPassword != value)
                {
                    _confirmPassword = value;
                    OnPropertyChanged();
                    ((Command)ChangePasswordCommand).ChangeCanExecute();
                }
            }
        }

        public ICommand ChangePasswordCommand { get; }

        public SettingsViewModel(AuthService authService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            LoadCurrentUser();

            ChangePasswordCommand = new Command(
                async () => await ExecuteChangePasswordCommand(),
                () => !IsBusy && !string.IsNullOrWhiteSpace(NewPassword) &&
                      !string.IsNullOrWhiteSpace(ConfirmPassword) &&
                      NewPassword == ConfirmPassword);
        }

        private void LoadCurrentUser()
        {
            var user = _authService.GetCurrentUser();
            if (user != null)
            {
                CurrentUser = $"{user.Name} ({user.Username})";
            }
            else
            {
                CurrentUser = "Usuário não autenticado";
            }
        }

        private async Task ExecuteChangePasswordCommand()
        {
            if (string.IsNullOrWhiteSpace(NewPassword))
            {
                StatusMessage = "Por favor, insira a nova senha";
                return;
            }

            if (NewPassword != ConfirmPassword)
            {
                StatusMessage = "As senhas não coincidem";
                return;
            }

            if (NewPassword.Length < 4)
            {
                StatusMessage = "A senha deve ter pelo menos 4 caracteres";
                return;
            }

            IsBusy = true;
            StatusMessage = "Alterando senha...";

            try
            {
                var result = await _authService.ChangePasswordAsync(NewPassword);

                if (result)
                {
                    StatusMessage = "Senha alterada com sucesso!";
                    NewPassword = string.Empty;
                    ConfirmPassword = string.Empty;
                }
                else
                {
                    StatusMessage = "Erro ao alterar senha. Usuário não autenticado.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Erro ao alterar senha: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"Erro ao alterar senha: {ex}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}