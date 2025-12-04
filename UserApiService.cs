using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GrapeCity.Forguncy.Log;

namespace WechatMiniProgramSSO;

public class UserApiService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    
    public UserApiService(string baseUrl)
    {
        _baseUrl = baseUrl;
        _httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
        // 重要：设置默认请求头（避免手动重复设置）
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task AddUsersAsync(string userName, string fullName, string email, string pwd, List<ExtendedProperty>? extendedProperty = null, Dictionary<string, string>? extendedProperties = null)
    {
        // 1. 构造与接口匹配的请求体（关键！）
        var request = new AddUsersRequest
        {
            UserInfos = new List<UserInfo>
            {
                new UserInfo
                {
                    UserName = userName,
                    FullName = fullName,
                    Email = email,
                    Password = pwd,
                    ExtendedPropertyList = extendedProperty,
                    // 注意：ExtendedProperties 会自动从 ExtendedPropertyList 生成（或直接赋值）
                    ExtendedProperties = extendedProperties
                }
            }
        };

        // 2. 序列化为 JSON（使用 .NET 8+ 的 System.Text.Json，避免 Newtonsoft 依赖）
        var json = JsonSerializer.Serialize(request, new JsonSerializerOptions
        {
            WriteIndented = true, // 可选：格式化输出（调试用）
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase // 与 ASP.NET Core 默认一致
        });

        // 3. 创建 HTTP 请求内容
        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json" // 必须设置！否则后端会返回 415
        );

        // 4. 发送请求（关键：使用正确的路由）
        var response = await _httpClient.PostAsync($"{this._baseUrl}/Manager/User/AddUsers", content);

        // 5. 处理响应
        if (response.IsSuccessStatusCode)
        {
            var responseContent = await response.Content.ReadAsStringAsync();
            Logger.Debug($"成功: {responseContent}");
        }
        else
        {
            Logger.Error($"失败: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}");
            throw new Exception($"请求失败: {response.StatusCode}");
        }
    }
}

// === 模型类（必须与后端一致）===
public class AddUsersRequest
{
    public required List<UserInfo> UserInfos { get; set; }
}

public class UserInfo
{
    public required string UserName { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string Password { get; set; }
    public List<ExtendedProperty>? ExtendedPropertyList { get; set; }
    public Dictionary<string, string>? ExtendedProperties { get; set; }
}

public class ExtendedProperty
{
    public string? PropertyName { get; set; }
    public string? Value { get; set; }
    public int? PropertyType { get; set; } // 0 表示普通字符串
    public string? PropertyDescription { get; set; }
}