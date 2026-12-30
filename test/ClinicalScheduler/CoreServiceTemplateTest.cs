using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;
using Viper.Services;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>
    /// Core services (service link sync, delete guard) and email templates (exclusive flags, delete guard).
    /// </summary>
    public sealed class CoreServiceTemplateTest : IDisposable
    {
        private readonly DbContextOptions<ClinicalSchedulerContext> _options = new DbContextOptionsBuilder<ClinicalSchedulerContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        private readonly ClinicalSchedulerContext _context;
        private readonly CoreServiceManagementService _cores;
        private readonly EmailTemplateService _templates;

        public CoreServiceTemplateTest()
        {
            _context = new ClinicalSchedulerContext(_options);
            _cores = new CoreServiceManagementService(_context);
            _templates = new EmailTemplateService(_context, new HtmlSanitizerService());

            _context.ClinicalEmphases.AddRange(
                new ClinicalEmphasis { ClinicalEmphasisId = 1, Name = "Small Animal" },
                new ClinicalEmphasis { ClinicalEmphasisId = 2, Name = "Unlinked" });
            _context.PrimaryEmphasisLinks.Add(new PrimaryEmphasisLink { Id = 1, ClinicalEmphasisId = 1 });
            _context.Services.AddRange(
                new Service { ServiceId = 1, ServiceName = "Surgery" },
                new Service { ServiceId = 2, ServiceName = "Medicine" },
                new Service { ServiceId = 3, ServiceName = "Cardiology" });
            _context.ExternalEmailTemplates.AddRange(
                new ExternalEmailTemplate { TemplateId = 1, Label = "Evaluation", IsDefault = true },
                new ExternalEmailTemplate { TemplateId = 2, Label = "Letter", ExternshipLetter = true },
                new ExternalEmailTemplate { TemplateId = 3, Label = "Spare" });
            _context.SaveChanges();
        }

        public void Dispose() => _context.Dispose();

        private static SaveCoreServiceRequest Core(params int[] serviceIds) =>
            new() { CoreName = " Core Surgery ", EmphasisId = 1, NumWeeks = 2, CoreOrder = 1, ServiceIds = [.. serviceIds] };

        private static SaveEmailTemplateRequest Template(bool isDefault, bool letter) =>
            new() { Label = "New", Text = "Hi %student%", FromEmail = "a@b.edu", FromName = "A", IsDefault = isDefault, ExternshipLetter = letter };

        [Fact]
        public async Task Emphases_AreThoseAPrimaryEmphasisLeadsTo()
        {
            var emphases = await _cores.GetEmphasesAsync(TestContext.Current.CancellationToken);

            Assert.Equal([1], emphases.Select(e => e.ClinicalEmphasisId));
        }

        [Fact]
        public async Task SavingACore_SyncsItsServiceLinks()
        {
            var ct = TestContext.Current.CancellationToken;

            var created = await _cores.CreateCoreServiceAsync(Core(1, 2), ct);
            var updated = await _cores.UpdateCoreServiceAsync(created.CoreId, Core(2, 3), ct);

            Assert.Equal("Core Surgery", created.CoreName);
            Assert.Equal(["Cardiology", "Medicine"], updated!.Services.Select(s => s.ServiceName));
            Assert.All(await _context.ServiceCoreServices.ToListAsync(ct), l => Assert.Equal(1, l.EmphasisId));
            Assert.Equal(2, await _context.ServiceCoreServices.CountAsync(ct));

            // Moving the core to another emphasis moves the links it keeps
            var moved = Core(2, 3);
            moved.EmphasisId = 2;
            await _cores.UpdateCoreServiceAsync(created.CoreId, moved, ct);
            Assert.All(await _context.ServiceCoreServices.ToListAsync(ct), l => Assert.Equal(2, l.EmphasisId));
        }

        [Fact]
        public async Task ACoreStudentsHaveUsed_CannotBeDeleted()
        {
            var ct = TestContext.Current.CancellationToken;
            var used = await _cores.CreateCoreServiceAsync(Core(1), ct);
            var unused = await _cores.CreateCoreServiceAsync(Core(2), ct);
            _context.StudentCoreServices.Add(new StudentCoreService { Id = 1, CoreId = used.CoreId });
            await _context.SaveChangesAsync(ct);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _cores.DeleteCoreServiceAsync(used.CoreId, ct));
            Assert.True(await _cores.DeleteCoreServiceAsync(unused.CoreId, ct));

            Assert.True((await _cores.GetCoreServicesAsync(1, ct)).Single().InUse);
            Assert.Equal(1, await _context.ServiceCoreServices.CountAsync(ct));
        }

        [Fact]
        public async Task HtmlTemplate_LosesScripts_WhenSavedAndWhenRead()
        {
            var ct = TestContext.Current.CancellationToken;
            const string Unsafe = "<p onclick=\"x()\">Hi %student%</p><script>x()</script>";
            _context.ExternalEmailTemplates.Add(new ExternalEmailTemplate { TemplateId = 4, Label = "Imported", Html = true, Text = Unsafe });
            await _context.SaveChangesAsync(ct);
            var request = Template(isDefault: false, letter: false);
            request.Html = true;
            request.Text = Unsafe;

            var saved = await _templates.SaveTemplateAsync(3, request, "mgr1", ct);
            var imported = (await _templates.GetTemplatesAsync(ct)).Single(t => t.TemplateId == 4);

            Assert.Equal("<p>Hi %student%</p>", saved!.Text);
            Assert.Equal("<p>Hi %student%</p>", (await _context.ExternalEmailTemplates.SingleAsync(t => t.TemplateId == 3, ct)).Text);
            Assert.Equal("<p>Hi %student%</p>", imported.Text);
        }

        [Fact]
        public async Task HtmlTemplate_WithNoWords_IsNotSaved()
        {
            var ct = TestContext.Current.CancellationToken;
            var request = Template(isDefault: false, letter: false);
            request.Html = true;
            request.Text = "<p>&nbsp;<br></p>";

            await Assert.ThrowsAsync<InvalidOperationException>(() => _templates.SaveTemplateAsync(3, request, "mgr1", ct));
        }

        [Theory]
        [InlineData("a@ucdavis.edu", true)]
        [InlineData("someone@example.com", true)]
        [InlineData("a@ucdavis", false)]
        [InlineData("Ann <a@ucdavis.edu>", false)]
        public void Template_FromEmail_MustBeAnAddress(string email, bool valid)
        {
            var request = Template(isDefault: false, letter: false);
            request.FromEmail = email;

            Assert.Equal(valid, Validator.TryValidateObject(request, new ValidationContext(request), null, validateAllProperties: true));
        }

        [Fact]
        public async Task Template_TakingAFlag_ClearsItOnTheOthers()
        {
            var ct = TestContext.Current.CancellationToken;

            var saved = await _templates.SaveTemplateAsync(3, Template(isDefault: true, letter: false), "mgr1", ct);

            Assert.Equal((true, "mgr1"), (saved!.IsDefault, saved.ModifiedBy));
            Assert.False((await _context.ExternalEmailTemplates.SingleAsync(t => t.TemplateId == 1, ct)).IsDefault);
            Assert.True((await _context.ExternalEmailTemplates.SingleAsync(t => t.TemplateId == 2, ct)).ExternshipLetter);
        }

        [Fact]
        public async Task Template_InUseByScheduledEmails_CannotBeDeletedOrLoseItsRole()
        {
            var ct = TestContext.Current.CancellationToken;

            await Assert.ThrowsAsync<InvalidOperationException>(() => _templates.DeleteTemplateAsync(1, ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _templates.SaveTemplateAsync(1, Template(isDefault: false, letter: false), "mgr1", ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _templates.SaveTemplateAsync(2, Template(isDefault: true, letter: false), "mgr1", ct));
            Assert.True(await _templates.DeleteTemplateAsync(3, ct));
        }

        [Fact]
        public async Task Template_PromotedByAnotherRequest_IsNotDeleted()
        {
            var ct = TestContext.Current.CancellationToken;
            await using (var other = new ClinicalSchedulerContext(_options))
            {
                await new EmailTemplateService(other, new HtmlSanitizerService()).SaveTemplateAsync(3, Template(isDefault: true, letter: false), "mgr2", ct);
            }

            // _context still tracks template 3 as it was before the other request
            await Assert.ThrowsAsync<InvalidOperationException>(() => _templates.DeleteTemplateAsync(3, ct));

            await using var check = new ClinicalSchedulerContext(_options);
            Assert.True((await check.ExternalEmailTemplates.SingleAsync(t => t.TemplateId == 3, ct)).IsDefault);
        }
    }
}
