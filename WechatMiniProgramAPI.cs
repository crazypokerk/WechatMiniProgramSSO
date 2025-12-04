using Newtonsoft.Json;

namespace WechatMiniProgramSSO;

public class WechatMiniProgramAPI
{
    // <summary>
    /// 获取用户手机号
    /// </summary>
    /// <param name="accessToken">接口调用凭证（access_token）</param>
    /// <param name="code">手机号获取凭证（由小程序前端通过wx.getPhoneNumber获取）</param>
    /// <returns>包含手机号信息的响应对象</returns>
    public static async Task<GetPhoneNumberResponse?> GetPhoneNumberAsync(string accessToken, string code)
    {
        // 构建请求URL，access_token作为URL参数
        string url = $"https://api.weixin.qq.com/wxa/business/getuserphonenumber?access_token={accessToken}";
            
        // 构建请求体
        var request = new GetPhoneNumberRequest { code = code };
        string jsonContent = JsonConvert.SerializeObject(request);
            
        // 调用HttpClientHelper发送POST请求
        string responseJson = await HttpClientHelper.PostAsync(url, jsonContent);
            
        // 反序列化响应
        return JsonConvert.DeserializeObject<GetPhoneNumberResponse>(responseJson);
    }
    
    /// <summary>
    /// 获取用户手机号请求模型
    /// </summary>
    public class GetPhoneNumberRequest
    {
        public string code { get; set; }
    }

    /// <summary>
    /// 获取用户手机号响应模型
    /// </summary>
    public class GetPhoneNumberResponse
    {
        public int errcode { get; set; }
        public string errmsg { get; set; }
        public PhoneInfo phone_info { get; set; }
    }

    /// <summary>
    /// 手机号信息
    /// </summary>
    public class PhoneInfo
    {
        public string phoneNumber { get; set; }  // 用户绑定的手机号（国外手机号会有区号）
        public string purePhoneNumber { get; set; }  // 没有区号的手机号
        public int countryCode { get; set; }  // 区号
        public Watermark watermark { get; set; }  // 数据水印
    }

    /// <summary>
    /// 数据水印
    /// </summary>
    public class Watermark
    {
        public int timestamp { get; set; }  // 用户获取手机号操作的时间戳
        public string appid { get; set; }  // 小程序appid
    }
}