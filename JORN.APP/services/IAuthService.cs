using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JORN.APP.AccessData.models.dtos;
using JORN.APP.AccessData.models.models;

namespace JORN.APP.services;
    public interface IAuthService    {

        Task<ApplicationUser> RegisterAsync(RegisterUserDto request);

        Task<TokenResponseDto> LoginAsync(UserDto request);

        Task<TokenResponseDto> LoginAsyncAlt(ApplicationUser request);

        Task<TokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request );

        Task<TokenResponseDto> CreateLimitedToken(ApplicationUser request);
        
    }
