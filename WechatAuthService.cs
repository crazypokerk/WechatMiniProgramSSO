using System.Security.Cryptography;
using System.Text;
using GrapeCity.Forguncy.Log;
using Newtonsoft.Json;

namespace WechatMiniProgramSSO;

public class WechatAuthService(string appId, string appSecret)
{
    public string? SessionKey = null;
    
    /// <summary>
    /// 通过code获取用户会话信息
    /// </summary>
    /// <param name="jsCode">通过wx.login获取的临时登录凭证</param>
    /// <returns>包含openid、session_key等信息的响应对象</returns>
    public async Task<WeChatCode2SessionResponse?> GetSessionAsync(string jsCode)
    {
        
        // 构建请求参数
        var parameters = new Dictionary<string, string>
        {
            { "appid", appId },
            { "secret", appSecret },
            { "js_code", jsCode },
            { "grant_type", "authorization_code" }
        };

        try
        {
            // 使用通用HTTP方法发送GET请求
            var response = await HttpClientHelper.GetAsync<WeChatCode2SessionResponse>(
                "https://api.weixin.qq.com/sns/jscode2session", 
                parameters
            );

            if (response != null)
            {
                var responseSessionKey = this.SessionKey;
                if (responseSessionKey != null)
                    response.SessionKey = responseSessionKey;
            }

            return response;
        }
        catch (Exception ex)
        {
            // 记录详细错误信息
            Logger.Error($"微信 code2Session 请求失败: {ex.Message}");
            if (ex.InnerException != null)
                Logger.Error($"内部异常: {ex.InnerException.Message}");
            throw;
        }
    }
    
    /// <summary>
    /// 检查登录态是否有效
    /// </summary>
    /// <param name="accessToken">接口调用凭证</param>
    /// <param name="signature">用户登录态签名</param>
    /// <param name="openid">用户唯一标识符</param>
    /// <param name="sigMethod">签名方法（目前只支持hmac_sha256）</param>
    /// <returns>检查结果</returns>
    public async Task<WeChatCheckSessionResponse?> CheckSessionAsync(
        string openid, 
        string sigMethod = "hmac_sha256")
    {
        string signature = null;
        // 构建请求URL
        string url = "https://api.weixin.qq.com/wxa/checksession";

        if (this.SessionKey != null)
        {
            byte[] sk = Encoding.UTF8.GetBytes(this.SessionKey);
            byte[] emptyString = Encoding.UTF8.GetBytes("");

            using (HMACSHA256 hmac = new HMACSHA256(sk))
            {
                byte[] hash = hmac.ComputeHash(emptyString);

                signature = Convert.ToBase64String(hash);
            }
        }

        var accessTokenObject = await GetAccessToken();
        if (accessTokenObject is null)
        {
            Logger.Error("微信checkSessionKey请求失败, accessToken未取到");
            throw new Exception();
        }
        
        // 添加查询参数
        var parameters = new Dictionary<string, string>
        {
            { "access_token", accessTokenObject?.AccessToken },
            { "signature", signature },
            { "openid", openid },
            { "sig_method", sigMethod }
        };
        
        try
        {
            // 使用通用HTTP方法发送请求
            return await HttpClientHelper.GetAsync<WeChatCheckSessionResponse>(url, parameters);
        }
        catch (Exception ex)
        {
            // 记录详细错误信息
            Logger.Error($"微信checkSessionKey请求失败: {ex.Message}");
            if (ex.InnerException != null)
                Logger.Error($"内部异常: {ex.InnerException.Message}");
            throw;
        }
    }

    public async Task<WeChatGetAccessTokenResponse?> GetAccessToken()
    {
        string url = "https://api.weixin.qq.com/cgi-bin/token";
        var parameters = new Dictionary<string, string>
        {
            {"grant_type", "client_credential"},
            {"appid", appId},
            {"secret", appSecret}
        };
        
        try
        {
            // 使用通用HTTP方法发送请求
            return await HttpClientHelper.GetAsync<WeChatGetAccessTokenResponse>(url, parameters);
        }
        catch (Exception ex)
        {
            // 记录详细错误信息
            Logger.Error($"微信getAccessToken请求失败: {ex.Message}");
            if (ex.InnerException != null)
                Logger.Error($"内部异常: {ex.InnerException.Message}");
            throw;
        }
    }
}

public class WeChatGetAccessTokenResponse
{
    [JsonProperty("access_token")]
    public string AccessToken { get; set; }
    
    [JsonProperty("expires_in")]
    public int ExpiresIn { get; set; }
}

public class WeChatCheckSessionResponse
{
    [JsonProperty("errcode")]
    public int ErrorCode { get; set; }
    
    [JsonProperty("errmsg")]
    public string ErrorMessage { get; set; }
    
    [JsonProperty("session_key")]
    public string SessionKey { get; set; }
}
public class WeChatCode2SessionResponse
{
    [JsonProperty("openid")]
    public string OpenId { get; set; }
    
    [JsonProperty("session_key")]
    public string SessionKey { get; set; }
    
    [JsonProperty("unionid")]
    public string UnionId { get; set; }
    
    [JsonProperty("errcode")]
    public int ErrorCode { get; set; }
    
    [JsonProperty("errmsg")]
    public string ErrorMessage { get; set; }
}