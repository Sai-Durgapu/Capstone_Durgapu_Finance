using FinanceBilling.Domain.Entities;
using FinanceBilling.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FinanceBilling.Infrastructure.Identity;

namespace FinanceBilling.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenGenerator _jwtTokenGenerator;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        JwtTokenGenerator jwtTokenGenerator)
    {
        _userManager = userManager;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        string email,
        string password)
    {
        var user =
            await _userManager.FindByEmailAsync(email);

        if (user == null)
        {
            return Unauthorized();
        }

        var validPassword =
            await _userManager.CheckPasswordAsync(
                user,
                password);

        if (!validPassword)
        {
            return Unauthorized();
        }

        var roles =
            await _userManager.GetRolesAsync(user);

        var token =
            _jwtTokenGenerator.GenerateToken(
                user,
                roles);

        return Ok(new
        {
            Token = token
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing != null)
        {
            return BadRequest("User with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors);
        }

        var role = "Customer";
        if (!string.IsNullOrWhiteSpace(request.Role) && 
            (request.Role == "Admin" || request.Role == "Manager" || request.Role == "Accountant" || request.Role == "Customer"))
        {
            role = request.Role;
        }

        await _userManager.AddToRoleAsync(user, role);

        return Ok(new { Message = "User registered successfully." });
    }

    [HttpPost("create-role")]
    public async Task<IActionResult> CreateRole([FromQuery] string roleName)
    {
        var roleManager = (RoleManager<IdentityRole>)HttpContext.RequestServices.GetService(typeof(RoleManager<IdentityRole>))!;
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return BadRequest("Role already exists.");
        }
        await roleManager.CreateAsync(new IdentityRole(roleName));
        return Ok("Role created successfully.");
    }
}

public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";
}