using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JORN.APP.Exception;


    public class BlacklistMiddleware {
         private readonly RequestDelegate _next;
         private readonly string _path = "ips_bloqueadas.txt";

         public BlacklistMiddleware(RequestDelegate next) => _next = next;

         public async Task InvokeAsync(HttpContext context) {

            var ip = context.Connection.RemoteIpAddress?.ToString();

            if (File.Exists(_path))
            {
                var bloqueadas = await File.ReadAllLinesAsync(_path);
                if (bloqueadas.Contains(ip))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsync("Tu IP ha sido bloqueda, si eres parte de ");
                    return; 
                }
            }
            await _next(context);
        }
    }
