using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System.Net.Mime;
using Yangtao.Hosting.Core.HttpErrorResult;
using Yangtao.Hosting.Extensions;

namespace Yangtao.Hosting.Mvc.Filters
{
    public class ExceptionFilter : IExceptionFilter
    {
        private readonly ILogger<ExceptionFilter> _logger;

        public ExceptionFilter(ILogger<ExceptionFilter> logger)
        {
            _logger = logger;
        }

        public void OnException(ExceptionContext context)
        {
            _logger.LogError(context.Exception, context.Exception.Message);
            context.ExceptionHandled = true;
            var errorResult = GetErrorResponse(context.Exception);
            context.Result = new ActionErrorResult(errorResult);
        }

        private static HttpErrorResult GetErrorResponse(Exception exception)
        {
            if (exception is HttpErrorResult error) return error;

            return new HttpErrorResult(500, -1, exception.Message);
        }
    }

    internal class ActionErrorResult : IActionResult
    {
        private readonly HttpErrorResult HttpErrorResult;

        public ActionErrorResult(HttpErrorResult errorResult)
        {
            HttpErrorResult = errorResult;
        }

        public async Task ExecuteResultAsync(ActionContext context)
        {
            context.HttpContext.Response.Clear();
            context.HttpContext.Response.StatusCode = HttpErrorResult.HttpStatusCode;

            var result = HttpErrorResult.GetErrorResultContent();
            if (result.IsNullOrEmpty())
            {
                await context.HttpContext.Response.BodyWriter.FlushAsync().AsTask();
                return;
            }

            context.HttpContext.Response.ContentType = MediaTypeNames.Application.Json;
            await context.HttpContext.Response.WriteAsync(result);
            await context.HttpContext.Response.CompleteAsync();
        }
    }
}
