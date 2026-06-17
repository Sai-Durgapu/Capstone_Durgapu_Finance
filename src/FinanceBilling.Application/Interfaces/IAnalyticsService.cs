using FinanceBilling.Application.DTOs.Analytics;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Interfaces;

public interface IAnalyticsService
{
    Task<AnalyticsDto> GetAnalyticsAsync();
}
