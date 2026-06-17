using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Infrastructure.Identity;
using FinanceBilling.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FinanceBilling.Infrastructure.Data;
using FinanceBilling.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using FinanceBilling.Web.Hubs;

namespace FinanceBilling.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICustomerRepository _customerRepository;
    private readonly FinanceDbContext _dbContext;
    private readonly IHubContext<NotificationHub> _hubContext;

    public AccountController(
        SignInManager<ApplicationUser> signInManager, 
        UserManager<ApplicationUser> userManager,
        ICustomerRepository customerRepository,
        FinanceDbContext dbContext,
        IHubContext<NotificationHub> hubContext)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _customerRepository = customerRepository;
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact the administrator.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            // RBAC Redirection logic
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Customer"))
            {
                // Find matching Customer record by Email
                var customers = await _customerRepository.GetAllAsync();
                var customer = customers.FirstOrDefault(c => !c.IsDeleted && c.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase));
                if (customer != null)
                {
                    return RedirectToAction("Details", "Customer", new { id = customer.Id });
                }
                
                // If user is a Customer but email has no matching profile in Customers list
                await _signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Access Denied: Customer profile is not registered in the system.");
                return View(model);
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Dashboard");
        }

        ModelState.AddModelError(string.Empty, "Invalid login attempt.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing != null)
        {
            ModelState.AddModelError("Email", "Email is already registered.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            var role = "Customer";
            if (model.Role == "Admin" || model.Role == "Manager" || model.Role == "Accountant" || model.Role == "Customer")
            {
                role = model.Role;
            }

            await _userManager.AddToRoleAsync(user, role);

            try
            {
                var notification = new Notification
                {
                    Message = $"New user registered: {model.Email} with role {role}",
                    Type = "info",
                    CreatedDate = DateTime.UtcNow
                };
                _dbContext.Notifications.Add(notification);
                await _dbContext.SaveChangesAsync();

                await _hubContext.Clients.All.SendAsync("ReceiveNotification", notification.Message, notification.Type);
            }
            catch (Exception)
            {
                // Fail-safe
            }

            // Log user in automatically if registering as a customer
            if (role == "Customer")
            {
                var customers = await _customerRepository.GetAllAsync();
                var customer = customers.FirstOrDefault(c => !c.IsDeleted && c.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase));
                if (customer != null)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Details", "Customer", new { id = customer.Id });
                }
            }

            // Otherwise redirect to Login
            TempData["SuccessMessage"] = "Registration successful. Please sign in.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpGet]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            // Display message anyway for security, but do not show link
            TempData["SuccessMessage"] = "If that email is registered, a password reset link has been generated.";
            return View(model);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var callbackUrl = Url.Action("ResetPassword", "Account", new { token, email = model.Email }, Request.Scheme);
        
        TempData["ResetLink"] = callbackUrl;
        TempData["SuccessMessage"] = "Password reset link generated successfully.";
        
        return View(model);
    }

    [HttpGet]
    public IActionResult ResetPassword(string? token = null, string? email = null)
    {
        if (token == null || email == null)
        {
            return BadRequest("A token and email must be provided for password reset.");
        }
        return View(new ResetPasswordViewModel { Token = token, Email = email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Your password has been reset successfully. Please sign in.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> ClearNotifications()
    {
        var notifications = _dbContext.Notifications.Where(n => !n.IsRead && !n.IsDeleted).ToList();
        foreach (var notif in notifications)
        {
            notif.IsRead = true;
        }
        await _dbContext.SaveChangesAsync();
        return Ok();
    }
}
