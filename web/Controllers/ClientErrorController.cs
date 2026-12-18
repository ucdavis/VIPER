using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Viper.Classes;
using Viper.Classes.Utilities;

namespace Viper.Controllers
{
    /// <summary>
    /// Receives errors the Vue app could not handle and writes them to the warning and error
    /// log, so front-end breakage shows up in Elastic next to server errors.
    /// </summary>
    [Route("/api/clientErrors")]
    public class ClientErrorController : ApiController
    {
        private readonly ILogger _logger;

        public ClientErrorController(ILoggerFactory loggerFactory)
        {
            // A fixed name, so Kibana can filter on logger: ClientError.
            _logger = loggerFactory.CreateLogger("ClientError");
        }

        [HttpPost]
        public IActionResult Report([FromBody] ClientErrorReport report)
        {
            // Warning, not Error: the error emails are for server faults, and one broken page
            // seen by many users would otherwise send many emails.
            _logger.LogWarning("Browser error on {Page} ({Source}): {ErrorMessage} | {ErrorStack}",
                LogSanitizer.SanitizeString(StripQuery(report.Page)),
                LogSanitizer.SanitizeString(report.Source),
                LogSanitizer.SanitizeString(report.Message),
                OneLine(report.Stack));
            return NoContent();
        }

        // Query strings can carry tickets and search terms, and the JSON log leaves them out too.
        private static readonly char[] QueryStart = ['?', '#'];
        private static string? StripQuery(string? url) => url?.Split(QueryStart)[0];

        // Keeps a stack readable in the plain-text debug log without letting it start new lines.
        private static string? OneLine(string? stack) => stack == null
            ? null
            : string.Join(" | ", stack.Split("\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(LogSanitizer.SanitizeString));
    }

    public class ClientErrorReport
    {
        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        [StringLength(8000)]
        public string? Stack { get; set; }

        [StringLength(2000)]
        public string? Page { get; set; }

        [StringLength(200)]
        public string? Source { get; set; }
    }
}
