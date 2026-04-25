using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JORN.APP.AccessData.models.dtos;
    public class TokenResponseDto
    {
        public required string AccessToken { get; set; }
        public required string RefreshToken { get; set; }
    }
