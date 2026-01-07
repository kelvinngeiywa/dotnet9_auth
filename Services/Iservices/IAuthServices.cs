using AuthDotnet9.Entities;
using AuthDotnet9.Entities.DTOs;

namespace AuthDotnet9.Services.Iservices;

public interface IAuthServices
{
    Task<User> RegisterAsync(UserDto request);
    Task<TokenResponseDto> LoginAsync(UserDto request);
    Task<TokenResponseDto> RefreshTokensAsync(RefreshTokenRequestDto request);
}