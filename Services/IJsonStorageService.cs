using System.Collections.Generic;
using System.Threading.Tasks;

namespace BloggingSystem.Services
{
    public interface IJsonStorageService
    {
        Task<List<T>> LoadAsync<T>(string fileName) where T : class;
        Task SaveAsync<T>(string fileName, List<T> data) where T : class;
    }
}
