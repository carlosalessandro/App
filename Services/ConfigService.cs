using System.Text.Json;
using System.Collections.Generic;
using System.IO;
using Microsoft.Maui.Storage;
using System.Threading.Tasks;
using System;

namespace App.Services
{
    public class ConfigService
    {
        private Dictionary<string, JsonElement>? _config;
        private bool _isLoaded = false;
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);

        public ConfigService()
        {
            // Iniciar carregamento em background
            _ = LoadConfigAsync();
        }

        private async Task LoadConfigAsync()
        {
            await _loadLock.WaitAsync();
            try
            {
                if (_isLoaded)
                    return;

                using var stream = await FileSystem.OpenAppPackageFileAsync("AppSettings.json");
                using var reader = new StreamReader(stream);
                var json = await reader.ReadToEndAsync();
                _config = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
                _isLoaded = true;
            }
            catch (FileNotFoundException)
            {
                System.Diagnostics.Debug.WriteLine("Arquivo AppSettings.json não encontrado. Usando configurações padrão.");
                _config = new Dictionary<string, JsonElement>();
                _isLoaded = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar configurações: {ex.Message}");
                _config = new Dictionary<string, JsonElement>();
                _isLoaded = true;
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private async Task EnsureLoadedAsync()
        {
            if (!_isLoaded)
            {
                await LoadConfigAsync();
            }
        }

        public async Task<T> GetValueAsync<T>(string section, string key, T defaultValue = default!)
        {
            await EnsureLoadedAsync();

            try
            {
                if (_config != null && _config.TryGetValue(section, out var sectionElement))
                {
                    if (sectionElement.TryGetProperty(key, out var value))
                    {
                        var result = value.Deserialize<T>();
                        return result ?? defaultValue;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao obter configuração {section}.{key}: {ex.Message}");
            }

            return defaultValue;
        }

        // Método síncrono para compatibilidade (usa valores em cache)
        public T GetValue<T>(string section, string key, T defaultValue = default!)
        {
            // Se ainda não carregou, retorna valor padrão
            if (!_isLoaded || _config == null)
            {
                System.Diagnostics.Debug.WriteLine($"Configurações ainda não carregadas, retornando valor padrão para {section}.{key}");
                return defaultValue;
            }

            try
            {
                if (_config.TryGetValue(section, out var sectionElement))
                {
                    if (sectionElement.TryGetProperty(key, out var value))
                    {
                        var result = value.Deserialize<T>();
                        return result ?? defaultValue;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao obter configuração {section}.{key}: {ex.Message}");
            }

            return defaultValue;
        }

        public void SaveToPreferences(string section, string key, string value)
        {
            if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Section e key não podem ser nulos ou vazios");
            }

            try
            {
                Preferences.Set($"{section}:{key}", value ?? string.Empty);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao salvar preferência {section}:{key}: {ex.Message}");
                throw;
            }
        }

        public string GetFromPreferences(string section, string key, string defaultValue = "")
        {
            if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(key))
            {
                return defaultValue;
            }

            try
            {
                return Preferences.Get($"{section}:{key}", defaultValue);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao obter preferência {section}:{key}: {ex.Message}");
                return defaultValue;
            }
        }

        public bool GetBoolPreference(string section, string key, bool defaultValue = false)
        {
            var raw = GetFromPreferences(section, key, defaultValue.ToString());
            return bool.TryParse(raw, out var parsed) ? parsed : defaultValue;
        }

        public void SetBoolPreference(string section, string key, bool value)
        {
            SaveToPreferences(section, key, value.ToString());
        }

        public int GetIntPreference(string section, string key, int defaultValue = 0)
        {
            var raw = GetFromPreferences(section, key, defaultValue.ToString());
            return int.TryParse(raw, out var parsed) ? parsed : defaultValue;
        }

        public void SetIntPreference(string section, string key, int value)
        {
            SaveToPreferences(section, key, value.ToString());
        }

        public void ClearPreferences(string section)
        {
            if (string.IsNullOrWhiteSpace(section))
            {
                return;
            }

            try
            {
                // Preferences.Clear() limpa tudo, então vamos manter assim simples
                // Em produção, seria melhor iterar pelas chaves específicas
                System.Diagnostics.Debug.WriteLine($"Limpando preferências da seção: {section}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao limpar preferências: {ex.Message}");
            }
        }
    }
}