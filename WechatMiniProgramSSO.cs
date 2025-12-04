using System.Net;
using System.Text;
using GrapeCity.Forguncy.ServerApi;
using GrapeCity.Forguncy.Log;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace WechatMiniProgramSSO;

public class WechatMiniProgramSso : ForguncyApi
{
    [Post]
    public async Task MiniProgramSsoForguncy()
    {
        var requestBody = await this.Context.Request.ReadFromJsonAsync<MiniProgramSsoRequestModel>();
        var code = "";
        var openId = "";
        Logger.Debug(requestBody?.ToString());
        if (requestBody != null)
        {
            code = requestBody.Code;
            openId = requestBody.OpenId;
        }

        var miniProgramConfig = GetMiniProgramConfig();
        var appKey = miniProgramConfig.AppKey;
        var appSecret = miniProgramConfig.AppSecret;
        var ssoPassword = miniProgramConfig.SsoPassword;

        Logger.Debug($"MiniProgramSsoForguncy: AppKey: {appKey}, AppSecret: {appSecret}");
        var accessToken = "";

        var authService = new WechatAuthService(appKey, appSecret);
        var accessTokenObj = await authService.GetAccessToken();
        if (accessTokenObj != null)
        {
            accessToken = accessTokenObj.AccessToken;
        }

        try
        {
            var phoneNumberResponse = await WechatMiniProgramAPI.GetPhoneNumberAsync(accessToken, code);
            var userPhone = phoneNumberResponse?.phone_info.purePhoneNumber;
            Logger.Debug($"Get user phone: {userPhone}");

            var addUserApiService = new UserApiService(this.UserInfos.UserServiceURL);
            if (userPhone != null)
            {
                await addUserApiService.AddUsersAsync(openId, userPhone, "wechatminiprogram@forguncy.com",
                    "123456");
            }

            if (!string.IsNullOrEmpty(ssoPassword) && !string.IsNullOrEmpty(openId))
            {
                var ssoResult = GetForguncySsoRedirectUrl(openId, ssoPassword);
                await this.Context.Response.WriteAsJsonAsync(JsonConvert.SerializeObject(
                    new MiniProgramSsoForguncyWebApiResponse
                    {
                        ErrorCode = 0,
                        ErrorMessage = "",
                        SsoToken = ssoResult[1],
                        RedirectUrl = ssoResult[0]
                    }));
            }
            else
            {
                await this.Context.Response.WriteAsJsonAsync(JsonConvert.SerializeObject(
                    new MiniProgramSsoForguncyWebApiResponse
                    {
                        ErrorCode = -1,
                        ErrorMessage = "Get redirect url failed",
                        SsoToken = "",
                        RedirectUrl = ""
                    }));
            }
        }
        catch (Exception e)
        {
            await this.Context.Response.WriteAsync(JsonConvert.SerializeObject(new GetCode2SessionWebApiResponse()
            {
                ErrorCode = -1,
                ErrorMessage = e.ToString()
            }));
            throw;
        }
    }

    [Post]
    public async Task GetMiniProgramCode2Session()
    {
        var requestBody = await this.Context.Request.ReadFromJsonAsync<SsoRequestModel>();

        var jsCode = "";

        Logger.Debug(requestBody?.ToString());

        if (requestBody is not null)
        {
            jsCode = requestBody.JsCode;
        }
        else
        {
            Logger.Error($"!!!Request body is null");
            throw new ArgumentNullException();
        }

        var miniProgramConfig = GetMiniProgramConfig();
        var appKey = miniProgramConfig.AppKey;
        var appSecret = miniProgramConfig.AppSecret;

        var authService = new WechatAuthService(appKey, appSecret);
        var weChatCode2SessionResponse = await authService.GetSessionAsync(jsCode);
        Logger.Debug(JsonConvert.SerializeObject(weChatCode2SessionResponse));

        if (weChatCode2SessionResponse != null && weChatCode2SessionResponse.ErrorCode != 0)
        {
            Logger.Error(
                $"Error Code: {weChatCode2SessionResponse.ErrorCode}, Error Message: {weChatCode2SessionResponse.ErrorMessage}");
            throw new Exception("Get Session Key Failed!");
        }

        /*
         * errcode
         * errmsg
         * openid
         * session_key session_key 有一定的时效性，其有效期由微信维护，对开发者透明。用户越久未使用小程序，登录态越可能过期；若用户一直在使用小程序，登录态则一直保持有效
         * unionid
         */

        await this.Context.Response.WriteAsync(JsonConvert.SerializeObject(new GetCode2SessionWebApiResponse()
        {
            ErrorCode = 0,
            ErrorMessage = "Get code2session success",
            OpenId = weChatCode2SessionResponse.OpenId
        }));
    }

    public static WechatMiniProgramConfig GetMiniProgramConfig()
    {
        var assembly = typeof(WechatMiniProgramSso).Assembly.Location;
        var configPath = Path.GetDirectoryName(assembly);
        var configFile = "";

        if (string.IsNullOrEmpty(configPath)) return null;
        configFile = Path.Combine(configPath, "miniconfig.json");

        WechatMiniProgramConfig? wechatMiniProgramConfig =
            JsonConvert.DeserializeObject<WechatMiniProgramConfig>(File.ReadAllText(configFile));
        if (wechatMiniProgramConfig != null)
        {
            Logger.Debug($"@@@SuccessInfo: Get WechatMiniProgramConfig Config Succeed: {wechatMiniProgramConfig}");
            return wechatMiniProgramConfig;
        }

        Logger.Error($"@@@ErrorInfo: Get WechatMiniProgramConfig Failed");
        throw new Exception($"@@@ErrorInfo: Get WechatMiniProgramConfig Failed");
    }

    private string[] GetForguncySsoRedirectUrl(string userName, string ssoPwd)
    {
        var baseUrl = this.AppBaseUrl.EndsWith("/") ? this.AppBaseUrl.TrimEnd('/') : this.AppBaseUrl;
        var resultUrl = "";

        using HttpClient client = new HttpClient();
        var ssoToken = GetUserToken(client, baseUrl, userName, ssoPwd).GetAwaiter().GetResult();
        if (ssoToken.StartsWith("Error:"))
        {
            Logger.Error($"@@@ErrorInfo: Get Forguncy Token Failed: {ssoToken}");
            throw new Exception($"@@@ErrorInfo: Get Forguncy Token Failed: {ssoToken}");
        }

        Logger.Debug($"!!!SuccessInfo: Get Forguncy Token Succeed: {ssoToken}");

        resultUrl = $"{baseUrl}?&token={ssoToken}";
        Logger.Debug($"!!!SuccessInfo: Get Forguncy result URL Succeed: {resultUrl}");

        return new string[] { resultUrl, ssoToken };
    }

    private async Task<string> GetUserToken(HttpClient httpClient, string baseUrl, string userName, string password)
    {
        try
        {
            var ssoUrl = $"{baseUrl}/SSO/GetUserToken";
            Logger.Debug($"@@@SuccessInfo: Get Forguncy APP SSO URL Succeed: {ssoUrl}");

            var requestData = new { userName, password };
            var json = System.Text.Json.JsonSerializer.Serialize(requestData);

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await httpClient.PostAsync(ssoUrl, content);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            Logger.Error($"@@@ErrorInfo: Failed to get SSO user token: {ex.Message}");
            throw new Exception($"@@@ErrorInfo: Failed to get SSO user token: {ex.Message}");
        }
    }
}

public abstract class WebApiResponse
{
    public int ErrorCode { get; set; }
    public string ErrorMessage { get; set; }
}

public class MiniProgramSsoForguncyWebApiResponse : WebApiResponse
{
    public string SsoToken { get; set; }
    public string RedirectUrl { get; set; }
}

public class GetCode2SessionWebApiResponse : WebApiResponse
{
    public string OpenId { get; set; }
}

public class MiniProgramSsoRequestModel
{
    public required string Code { get; set; }
    public required string OpenId { get; set; }
}

public class SsoRequestModel
{
    public required string JsCode { get; init; }
}

public class WechatMiniProgramConfig
{
    public string AppKey { get; set; }
    public string AppSecret { get; set; }
    public string SsoPassword { get; set; }
}