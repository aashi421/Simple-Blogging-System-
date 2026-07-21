using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;

namespace BloggingSystem.Services
{
    public class JsonStorageService : IJsonStorageService
    {
        private readonly string _dataDirectory;
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

        public JsonStorageService(IWebHostEnvironment webHostEnvironment)
        {
            // Store data in the project root / Data directory
            _dataDirectory = Path.Combine(webHostEnvironment.ContentRootPath, "Data");
            if (!Directory.Exists(_dataDirectory))
            {
                Directory.CreateDirectory(_dataDirectory);
            }
        }

        private SemaphoreSlim GetLock(string fileName)
        {
            return _locks.GetOrAdd(fileName, _ => new SemaphoreSlim(1, 1));
        }

        public async Task<List<T>> LoadAsync<T>(string fileName) where T : class
        {
            string filePath = Path.Combine(_dataDirectory, fileName);
            if (!File.Exists(filePath))
            {
                return new List<T>();
            }

            var fileLock = GetLock(fileName);
            await fileLock.WaitAsync();

            try
            {
                string json = await File.ReadAllTextAsync(filePath);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<List<T>>(json, options) ?? new List<T>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading file {fileName}: {ex.Message}");
                return new List<T>();
            }
            finally
            {
                fileLock.Release();
            }
        }

        public async Task SaveAsync<T>(string fileName, List<T> data) where T : class
        {
            string filePath = Path.Combine(_dataDirectory, fileName);
            var fileLock = GetLock(fileName);
            await fileLock.WaitAsync();

            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(data, options);
                await File.WriteAllTextAsync(filePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error writing file {fileName}: {ex.Message}");
                throw;
            }
            finally
            {
                fileLock.Release();
            }
        }
    }
}
