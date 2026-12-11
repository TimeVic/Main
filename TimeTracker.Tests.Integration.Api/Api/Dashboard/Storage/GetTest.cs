using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TimeTracker.Business.Common.Constants.Storage;
using TimeTracker.Business.Common.Exceptions.Api;
using TimeTracker.Business.Common.Extensions;
using TimeTracker.Business.Orm.Entities;
using TimeTracker.Business.Orm.Entities.Tasks;
using TimeTracker.Business.Orm.Entities.User;
using TimeTracker.Business.Services.Storage;
using TimeTracker.Business.Testing.Seeders.Entity.Task;
using TimeTracker.Tests.Integration.Api.Core;

namespace TimeTracker.Tests.Integration.Api.Api.Dashboard.Storage;

public class GetTest: BaseTest
{
    private readonly string Url = "/dashboard/storage/file/{0}";
    
    private readonly UserEntity _user;
    private readonly string _jwtToken;
    private readonly ITaskSeeder _taskSeeder;
    
    private readonly TaskEntity _task;
    private readonly IFileStorage _fileStorage;
    private readonly StoredFileEntity _uploadedFile;

    public GetTest(ApiCustomWebApplicationFactory factory) : base(factory)
    {
        _taskSeeder = ServiceProvider.GetRequiredService<ITaskSeeder>();
        _fileStorage = ServiceProvider.GetRequiredService<IFileStorage>();

        (_jwtToken, _user, var workspace) = UserSeeder.CreateAuthorizedAsync().Result;
        _task = _taskSeeder.CreateAsync(user: _user).Result;
        
        _uploadedFile = _fileStorage.PutFileAsync(_task, CreateFormFile(), StoredFileType.Attachment).Result;
        FlushDbChanges().Wait();
    }

    [Fact]
    public async Task NonAuthorizedCanNotDoIt()
    {
        var response = await GetRequestAsAnonymousAsync(
            string.Format(Url, _uploadedFile.Id)
        );
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Fact]
    public async Task ShouldDownloadFile()
    {
        var response = await GetRequestAsync(
            string.Format(Url, _uploadedFile.Id),
            _jwtToken
        );
        await response.EnsureSuccessStatusCodeWithoutError();

        var fileContent = await response.Content.ReadAsStringAsync();
        Assert.NotEmpty(fileContent);
    }
    
    [Fact]
    public async Task ShouldDownloadFileWithQueryToken()
    {
        var response = await GetRequestAsync(
            string.Format(Url, _uploadedFile.Id),
            null!,
            new Dictionary<string, string>()
            {
                { "api_token", _jwtToken }
            }
        );
        response.EnsureSuccessStatusCode();

        var fileContent = await response.Content.ReadAsStringAsync();
        Assert.NotEmpty(fileContent);
    }
    
    [Fact]
    public async Task ShouldDownloadIfHasNotAccessToEntity()
    {
        var (otherToken, user2, otherWorkspace) = await UserSeeder.CreateAuthorizedAsync();
        var task = _taskSeeder.CreateAsync(user: user2).Result;
        
        var response = await GetRequestAsync(
            string.Format(Url, _uploadedFile.Id),
            otherToken
        );
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.GetJsonResponseAsync<object>();
        Assert.Equal(new HasNoAccessException().GetTypeName(), error.ErrorCode);
    }

    [Fact]
    public async Task ShouldReturnAttachmentContentDispositionWhenIsDownloadTrue()
    {
        var response = await GetRequestAsync(
            string.Format(Url, _uploadedFile.Id),
            _jwtToken,
            new Dictionary<string, string>
            {
                { "isDownload", "true" }
            }
        );
        await response.EnsureSuccessStatusCodeWithoutError();

        var contentDisposition = response.Content.Headers.ContentDisposition;
        Assert.NotNull(contentDisposition);
        Assert.Equal("attachment", contentDisposition.DispositionType);
        var downloadFileName = contentDisposition.FileNameStar ?? contentDisposition.FileName?.Trim('"');
        Assert.Equal(_uploadedFile.OriginalFileName, downloadFileName);

        var fileContent = await response.Content.ReadAsStringAsync();
        Assert.NotEmpty(fileContent);
    }

    [Fact]
    public async Task ShouldNotReturnAttachmentContentDispositionByDefault()
    {
        var response = await GetRequestAsync(
            string.Format(Url, _uploadedFile.Id),
            _jwtToken
        );
        await response.EnsureSuccessStatusCodeWithoutError();

        var contentDisposition = response.Content.Headers.ContentDisposition;
        Assert.NotEqual("attachment", contentDisposition?.DispositionType);
    }

    [Fact]
    public async Task NonAuthorizedCanNotDownloadWithIsDownloadTrue()
    {
        var response = await GetRequestAsAnonymousAsync(
            string.Format(Url, _uploadedFile.Id),
            new Dictionary<string, string>
            {
                { "isDownload", "true" }
            }
        );
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ShouldNotDownloadWithIsDownloadTrueIfHasNotAccess()
    {
        var (otherToken, user2, otherWorkspace) = await UserSeeder.CreateAuthorizedAsync();
        _ = await _taskSeeder.CreateAsync(user: user2);

        var response = await GetRequestAsync(
            string.Format(Url, _uploadedFile.Id),
            otherToken,
            new Dictionary<string, string>
            {
                { "isDownload", "true" }
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.GetJsonResponseAsync<object>();
        Assert.Equal(new HasNoAccessException().GetTypeName(), error.ErrorCode);
    }

    [Fact]
    public async Task ShouldReturnNotFoundWhenDownloadingMissingFile()
    {
        var response = await GetRequestAsync(
            string.Format(Url, Guid.NewGuid()),
            _jwtToken,
            new Dictionary<string, string>
            {
                { "isDownload", "true" }
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.GetJsonResponseAsync<object>();
        Assert.Equal(new RecordNotFoundException().GetTypeName(), error.ErrorCode);
    }
}
