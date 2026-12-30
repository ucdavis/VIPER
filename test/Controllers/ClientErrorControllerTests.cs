using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Controllers;
using Viper.test.Classes;

namespace Viper.test.Controllers
{
    public sealed class ClientErrorControllerTests
    {
        private readonly CapturingLogger _logger = new();
        private readonly ClientErrorController _controller;

        public ClientErrorControllerTests()
        {
            var factory = Substitute.For<ILoggerFactory>();
            factory.CreateLogger("ClientError").Returns(_logger);
            _controller = new ClientErrorController(factory);
        }

        [Fact]
        public void Report_LogsOneLineWithoutQueryString()
        {
            var result = _controller.Report(new ClientErrorReport
            {
                Message = "boom\r\nforged line",
                Stack = "Error: boom\n    at a (x.js:1)\n    at b (y.js:2)\n",
                Page = "/2/Effort/202604?ticket=ST-123#top",
                Source = "vue: render function",
            });

            Assert.IsType<NoContentResult>(result);
            var entry = _logger.Entry!;
            Assert.Equal("/2/Effort/202604", entry["Page"]);
            Assert.Equal("boomforged line", entry["ErrorMessage"]);
            Assert.Equal("Error: boom | at a (x.js:1) | at b (y.js:2)", entry["ErrorStack"]);
            Assert.Equal("vue: render function", entry["Source"]);
        }

        [Fact]
        public void Report_AllowsMissingOptionalFields()
        {
            _controller.Report(new ClientErrorReport { Message = "boom" });

            var entry = _logger.Entry!;
            Assert.Null(entry["Page"]);
            Assert.Null(entry["ErrorStack"]);
        }
    }
}
