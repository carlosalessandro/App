using CommunityToolkit.Mvvm.ComponentModel;

namespace App.ViewModels
{
    /// <summary>
    /// Classe base para ViewModels usando CommunityToolkit.Mvvm
    /// </summary>
    public abstract partial class BaseViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        /// <summary>
        /// Indica se há erro
        /// </summary>
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        /// <summary>
        /// Executa uma ação de forma segura com tratamento de erro
        /// </summary>
        protected async Task ExecuteSafeAsync(Func<Task> action, string? loadingMessage = null)
        {
            try
            {
                ErrorMessage = string.Empty;
                IsBusy = true;

                await action();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
                await OnErrorOccurred(ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Executa uma função de forma segura com tratamento de erro
        /// </summary>
        protected async Task<T?> ExecuteSafeAsync<T>(Func<Task<T>> func, string? loadingMessage = null)
        {
            try
            {
                ErrorMessage = string.Empty;
                IsBusy = true;

                return await func();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
                await OnErrorOccurred(ex);
                return default;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Chamado quando um erro ocorre
        /// </summary>
        protected virtual Task OnErrorOccurred(Exception exception)
        {
            // Log do erro pode ser implementado aqui
            System.Diagnostics.Debug.WriteLine($"[{GetType().Name}] Erro: {exception.Message}");
            return Task.CompletedTask;
        }

        /// <summary>
        /// Limpa mensagens de erro
        /// </summary>
        public void ClearError()
        {
            ErrorMessage = string.Empty;
        }
    }
}
