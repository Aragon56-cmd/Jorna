using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net;
using System.Text.Json;
using Polly.CircuitBreaker;
using static JORN.APP.Exceptions.BaseException;
using JORN.APP.AccessData.models.dtos;


namespace JORN.APP.Exceptions;
    public class ExceptionMiddleware {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        
        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger) {
        _next = next;
        _logger = logger;

        }

        
        public async Task InvokeAsync(HttpContext context) {
            try
            {
                await _next(context);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error no controlado.");
                await HandleExceptionAsync(context, ex);
            }
        }

    private static Task HandleExceptionAsync(HttpContext context, System.Exception exception) {
        context.Response.ContentType = "application/json";
        
        int statusCode = exception switch  {
            System.Text.Json.JsonException => (int)HttpStatusCode.BadRequest,
            FluentValidation.ValidationException => (int)HttpStatusCode.BadRequest,
            
            NotFoundException => (int)HttpStatusCode.NotFound,
            BadRequestException => (int)HttpStatusCode.BadRequest,
          
            Polly.CircuitBreaker.BrokenCircuitException => (int)HttpStatusCode.ServiceUnavailable,
           
            Polly.Timeout.TimeoutRejectedException => (int)HttpStatusCode.GatewayTimeout, 
            _ => (int)HttpStatusCode.InternalServerError , 
        };

            context.Response.StatusCode = statusCode;
            object respuestaFinal;
            if (exception is FluentValidation.ValidationException validationEx)
            {
                respuestaFinal = new {
                    estatus = false,
                    mensaje = "Errores de validación",
                    datos = validationEx.Errors.Select(x => new { campo = x.PropertyName, error = x.ErrorMessage })
                };
            }
            else
            {
                string mensaje = exception switch
                {
                    System.Text.Json.JsonException => "El JSON enviado tiene un error de sintaxis o tipos incompatibles.",
                    Polly.CircuitBreaker.BrokenCircuitException => "El servicio está saturado...",
                    Polly.Timeout.TimeoutRejectedException => "La operación tardó demasiado...",
                    _ => exception.Message
                };
                 respuestaFinal = new RespuestaApi<object>(statusCode, mensaje);
            }

            return context.Response.WriteAsync(JsonSerializer.Serialize(respuestaFinal));
    }
}