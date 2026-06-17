using FinanceBilling.Web.Models;
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceBilling.Web.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class AnalyticsController : Controller
{
    private readonly IConfiguration _configuration;

    public AnalyticsController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            var baseUrl = _configuration["ApiSettings:BaseUrl"];
            using var client = new HttpClient();

            var analytics = await client.GetFromJsonAsync<AnalyticsViewModel>($"{baseUrl}/api/Analytics");

            return View(analytics ?? new AnalyticsViewModel());
        }
        catch
        {
            return View(new AnalyticsViewModel());
        }
    }
}
