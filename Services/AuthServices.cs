using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthDotnet9.Data;
using AuthDotnet9.Entities;
using AuthDotnet9.Entities.DTOs;
using AuthDotnet9.Services.Iservices;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AuthDotnet9.Services;

public class AuthServices(AppDbContext dbContext, IConfiguration configuration): IAuthServices
{
    public async Task<User> RegisterAsync(UserDto request)
    {
        if (await dbContext.users.AnyAsync(user => user.Username == request.Username))
        {
            return null;
        }
        var user= new User();
        var hashedPassword = new PasswordHasher<User>().HashPassword(user, request.Password);

        user.Username = request.Username;
        user.HashedPassword = hashedPassword;

        dbContext.users.Add(user);
        await dbContext.SaveChangesAsync();
        return user;
    }

    public async Task<TokenResponseDto> LoginAsync(UserDto request)
    {
        var user = await dbContext.users.FirstOrDefaultAsync(user => user.Username == request.Username);
        if (user is null)
        {
            return null;
        }

        var hasher = new PasswordHasher<User>(
            new OptionsWrapper<PasswordHasherOptions>(
                new PasswordHasherOptions{ IterationCount = 10000}));
        
        if (hasher.VerifyHashedPassword(user, user.HashedPassword, request.Password)
            == PasswordVerificationResult.Failed)
        {
            return null;
        }

        // if (new PasswordHasher<User>().VerifyHashedPassword(user, user.HashedPassword, request.Password)
        //     == PasswordVerificationResult.Failed)
        // {
        //     return null;
        // }

        //var token = GenerateToken(user);
        // var response = new TokenResponseDto
        // {
        //     AccessToken = GenerateToken(user),
        //     RefreshToken = await GenerateAndSaveRefreshTokenAsync(user)
        //
        // };
        return await CreateTokenResponse(user);
    }

    private async Task<TokenResponseDto> CreateTokenResponse(User user)
    {
        return new TokenResponseDto
        {
            AccessToken = GenerateToken(user),
            RefreshToken = await GenerateAndSaveRefreshTokenAsync(user)
        };
    }

    public async Task<TokenResponseDto> RefreshTokensAsync(RefreshTokenRequestDto request)
    {
        var user = await ValidateRefreshTokenAsync(request.UserId, request.RefreshToken);
        if(user is null)
        {
            return null;
        }

        return await CreateTokenResponse(user);

    }

    private async Task<User> ValidateRefreshTokenAsync(Guid UserId,string refreshToken)
    {
        var user=await dbContext.users.FindAsync(UserId);
        if (user is null || user.RefreshToken != refreshToken ||
            user.RefreshTokenExpiryTime <= DateTime.Now)
        {
            return null;
        }

        return user;
    }

    private string GenerateRefreshToken()
    {
        var randomString=new Byte[32];
        using var rng=RandomNumberGenerator.Create();
        rng.GetBytes(randomString);
        return Convert.ToBase64String(randomString);
        
    }

    private async Task<string> GenerateAndSaveRefreshTokenAsync(User user)
    {
        var refreshToken = GenerateRefreshToken();
        user.RefreshToken=refreshToken;
        user.RefreshTokenExpiryTime = DateTime.Now.AddDays(7);
        await dbContext.SaveChangesAsync();
        return refreshToken;
    }
    
    private string GenerateToken(User user)
    {
        var claims = new List<Claim>
        {
            
            new Claim(ClaimTypes.NameIdentifier,user.Id.ToString()),
            new Claim(ClaimTypes.Name,user.Username),
            new Claim(ClaimTypes.Role,user.Role)

        };
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration.GetValue<string>("Jwt:Token")!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: configuration.GetValue<string>("Jwt:Issuer"),
            audience:configuration.GetValue<string>("Jwt:Audience"),
            claims: claims,
            expires: DateTime.Now.AddHours(2),
            signingCredentials:creds
            
        );
        
        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }
}