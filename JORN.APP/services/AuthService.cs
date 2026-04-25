using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using JORN.APP.AccessData;
using JORN.APP.AccessData.models.dtos;
using JORN.APP.AccessData.models.models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace JORN.APP.services;

public class AuthService(ApplicationDbContext context, 
                         IConfiguration _configuration,
                         ILogger<AuthService> _logger, 
                         UserManager<ApplicationUser> _userManager,
                         RoleManager<IdentityRole<int>> _roleManager,
                         SignInManager<ApplicationUser> _signInManager ) : IAuthService {


    public async Task<ApplicationUser> RegisterAsync(RegisterUserDto request)   {
            
            if (request == null) throw new System.Text.Json.JsonException("El cuerpo de la solicitud es nulo o tiene tipos de datos incompatibles.");
            var role = await _roleManager.FindByIdAsync(request.RoleId.ToString());
            var _user = await _userManager.FindByEmailAsync(request.Email);

            if (role == null) return null; 
            if (_user != null) return null; 

             var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                Nombre = request.Nombre,
                Apellido = request.Apellido,
                FechaRegistro = DateTime.Now , 
                TwoFactorEnabled =  false
            };

             var result = await _userManager.CreateAsync(user, request.Password);

             if (result.Succeeded)
            {
               await _userManager.AddToRoleAsync(user, role.Name!);

               return user;
            }

            return null;
    }

    public async Task<TokenResponseDto> LoginAsync(UserDto request) {
        var _user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (_user is null) return null; 
        var result = await _signInManager.CheckPasswordSignInAsync(_user, request.PasswordHash, lockoutOnFailure: false);
        if (result.Succeeded) return await CreateTokenResponse(_user);
        return null;

    }

    public async Task<TokenResponseDto> LoginAsyncAlt(ApplicationUser request) {

        var _user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (_user is null) return null; 
        var result = await _signInManager.CheckPasswordSignInAsync(_user, request.PasswordHash, lockoutOnFailure: false);
    
        _logger.LogWarning("result.IsLockedOut -" + result.IsLockedOut);
        _logger.LogWarning("result.IsNotAllowed - : " + result.IsNotAllowed);
        _logger.LogWarning("result.RequiresTwoFactor - " + result.RequiresTwoFactor);

        return await CreateTokenResponse(request);
    }

    public async Task<TokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
       
        var user = await ValidateRefreshTokenAsync(request.UserId, request.RefreshToken);
        if (user is null)
        {
            return null; 
        }
        return await CreateTokenResponse(user);
    
    }



    private async Task<TokenResponseDto> CreateTokenResponse(ApplicationUser user)
    {
            return new TokenResponseDto
            {
                AccessToken = await CreateToken(user),
                RefreshToken = await GenerateAndSaveRefreshTokenAsync(user)
            };
    }


    private async Task<ApplicationUser> ValidateRefreshTokenAsync(int userId , string refreshToken) {
          var _user = await _userManager.FindByIdAsync(userId.ToString());
          if(_user is null || _user.refreshToken != refreshToken || _user.refreshTokenExpiryTime <= DateTime.Now) {
            return null;
          }
          return _user;
    }


    private string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }


    private async Task<string> GenerateAndSaveRefreshTokenAsync(ApplicationUser user)
    {
         var refreshToken = GenerateRefreshToken();
        user.refreshToken = refreshToken;
        user.refreshTokenExpiryTime = DateTime.Now.AddDays(7);
        await context.SaveChangesAsync();
        return refreshToken;
    }


    private async Task<string> CreateToken(ApplicationUser user ) {

        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name , string.Format("{0} {1}", user.Nombre, user.Apellido)),
            new Claim(ClaimTypes.Email , string.Format("{0}", user.Email)),
            new Claim(ClaimTypes.NameIdentifier , user.Id.ToString()),
            new Claim("TwoFactorEnabled" , user.TwoFactorEnabled.ToString())
        };

        if(roles != null)
        {
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        } else
        {
            claims.Add(new Claim(ClaimTypes.Role, null));
        }

        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_configuration.GetValue<string>("Jwt:Key")!));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);

                var tokenDescriptor = new JwtSecurityToken(
                issuer: _configuration.GetValue<string>("Jwt:Issuer"),
                audience: _configuration.GetValue<string>("Jwt:Audience"),
                claims: claims,
                expires: DateTime.Now.AddHours(2),
                signingCredentials: creds
            );
        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }
    


    public async Task<TokenResponseDto> CreateLimitedToken(ApplicationUser user ) {

        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name , string.Format("{0} {1}", user.Nombre, user.Apellido)),
            new Claim(ClaimTypes.Email , string.Format("{0}", user.Email)),
            new Claim(ClaimTypes.NameIdentifier , user.Id.ToString()),
            new Claim("TwoFactorEnabled" , user.TwoFactorEnabled.ToString()),
            new Claim("Step", "PreAuth2FA")

        };

        if(roles != null)
        {
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        } else
        {
            claims.Add(new Claim(ClaimTypes.Role, null));
        }

        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_configuration.GetValue<string>("Jwt:Key")!));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);
                var tokenDescriptor = new JwtSecurityToken(
                issuer: _configuration.GetValue<string>("Jwt:Issuer"),
                audience: _configuration.GetValue<string>("Jwt:Audience"),
                claims: claims,
                expires: DateTime.Now.AddMinutes(10),
                signingCredentials: creds
            );

             return new TokenResponseDto
            {
                AccessToken = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor),
                RefreshToken = ""
            };
    }


}
