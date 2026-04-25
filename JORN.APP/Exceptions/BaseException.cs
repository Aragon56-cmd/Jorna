using System.Net;


namespace JORN.APP.Exceptions;

    public class BaseException : System.Exception {
         public HttpStatusCode StatusCode { get; }

        protected BaseException(string message, HttpStatusCode statusCode) : base(message)
        {
            StatusCode = statusCode;
        }
        // Error 404
        public class NotFoundException(string message) 
            : BaseException(message, HttpStatusCode.NotFound);

        // Error 400
        public class BadRequestException(string message) 
            : BaseException(message, HttpStatusCode.BadRequest);

        // Error 401
        public class UnauthorizedException(string message) 
            : BaseException(message, HttpStatusCode.Unauthorized);
    }
