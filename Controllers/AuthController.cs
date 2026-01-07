using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthDotnet9.Entities;
using AuthDotnet9.Entities.DTOs;
using AuthDotnet9.Services.Iservices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace AuthDotnet9.Controllers;
[ApiController]
[Route("api/[controller]")]

public class AuthController(IAuthServices authServices):ControllerBase
{
    
    [HttpPost("register")]
    public async Task<ActionResult<User>> Register(UserDto request)
    {
        var user = await authServices.RegisterAsync(request);
        if (user is null)
        {
            return BadRequest("Username already exists!!");
        }
        return Ok(user);
    }
    
    [HttpPost("login")]
    public async Task<ActionResult<TokenResponseDto>> Login(UserDto request)
    {
        var result= await authServices.LoginAsync(request);
        if(result is null)
        {
            return BadRequest("Username or password is wrong!!");
        }
        return Ok(result);
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<TokenResponseDto>> RefreshToken(RefreshTokenRequestDto request)
    {
        var result = await authServices.RefreshTokensAsync(request);
        if (result is null || result.AccessToken is null || result.RefreshToken is null)
        {
            return Unauthorized("Invalid refresh token");
        }

        return Ok(result);
    }
    
    [Authorize]
    [HttpGet]
    public IActionResult AuthenticatedUsers()
    {
        return Ok("You are allowed to access this endpoint");
    }
    
    [Authorize(Roles = "Admin")]
    [HttpGet("admin-only")]
    public IActionResult AdminOnly()
    {
        return Ok("Welcome to admin lounge!!");
    }
    
    
    
}
