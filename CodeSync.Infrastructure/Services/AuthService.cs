using CodeSync.Domain.Entities;
using CodeSync.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

public class AuthService : IAuthService
{
    public readonly AppDbContext _dbContext;
    public readonly JwtSetting _jwtSetting;
    public AuthService(AppDbContext dbContext, IOptions<JwtSetting> jwtOptions)
    {
        _dbContext = dbContext;
        _jwtSetting = jwtOptions.Value;
    }

    private string GenerateAccessToken(User user)
    {

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Username)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSetting.key));

        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSetting.issure,
            audience: _jwtSetting.audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSetting.ExpiryMinutes),
            signingCredentials: signingCredentials
        );
        return new JwtSecurityTokenHandler().WriteToken(token);;
    }

    public async Task RegisterAsync(RegisterRequest request)
    {
        bool emailExists = await _dbContext.Users.AnyAsync(x => x.Email == request.Email);

        if (emailExists)
            throw new Exception("Email already exists");

        string hash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var user = new User
        {
            Id = Guid.NewGuid(),

            Username = request.Username,

            Email = request.Email,

            PasswordHash = hash,

            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Users.Add(user);

        await _dbContext.SaveChangesAsync();
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Email == request.Email);
        if(user == null) 
            throw new Exception("Wrong Credential");

        bool isValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
        if (!isValid)
        {
            throw new Exception("Wrong Password! Try Again.");
        }

        var accessToken = GenerateAccessToken(user);

        string refreshToken = Guid.NewGuid().ToString();

        _dbContext.RefreshTokens.Add(
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Token = refreshToken,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            }
        );

        await _dbContext.SaveChangesAsync();

        return new AuthResponse{
            AccessToken = accessToken, 
            RefreshToken = refreshToken
        };
    }
}