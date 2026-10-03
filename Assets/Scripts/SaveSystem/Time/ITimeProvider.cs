using System;
using System.Threading.Tasks;

namespace SaveSystem.Time
{
    public interface ITimeProvider
    {
        Task<DateTime> GetCurrentUtcTimeAsync();
    }
}
