using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JORN.APP.AccessData.models.dtos;
    public class RefreshTokenRequestDto
    {
        public int UserId { get; set; }
        public required string RefreshToken { get; set; }
    }

     public class RefreshTokenRequestDto_
    {
        public required string RefreshToken { get; set; }
    }

