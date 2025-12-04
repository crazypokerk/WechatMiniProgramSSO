namespace WechatMiniProgramSSO;

using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

public static class HttpClientHelper
{
    private static readonly HttpClient HttpClient = new HttpClient();
    
    static HttpClientHelper()
    {
        // 设置默认请求头
        HttpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("WeChatMiniProgram/1.0");
    }

    /// <summary>
    /// 发送GET请求
    /// </summary>
    /// <param name="url">请求URL</param>
    /// <param name="parameters">请求参数</param>
    /// <param name="timeout">超时时间(秒)</param>
    /// <returns>响应内容</returns>
    public static async Task<string> GetAsync(string url, Dictionary<string, string> parameters = null, int timeout = 30)
    {
        // 添加查询参数
        if (parameters != null && parameters.Count > 0)
        {
            url += url.Contains('?') ? "&" : "?";
            url += string.Join("&", parameters.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
        }

        // 设置超时
        var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(timeout));
        
        try
        {
            var response = await HttpClient.GetAsync(url, cts.Token);
            response.EnsureSuccessStatusCode(); // 会抛出异常如果状态码不是200
            return await response.Content.ReadAsStringAsync();
        }
        catch (HttpRequestException ex)
        {
            throw new Exception($"HTTP请求失败: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new Exception($"请求超时: {url}", ex);
        }
    }

    /// <summary>
    /// 发送POST请求（JSON格式）
    /// </summary>
    /// <param name="url">请求URL</param>
    /// <param name="jsonContent">JSON内容</param>
    /// <param name="timeout">超时时间(秒)</param>
    /// <returns>响应内容</returns>
    public static async Task<string> PostAsync(string url, string jsonContent, int timeout = 30)
    {
        var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
        
        var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(timeout));
        
        try
        {
            var response = await HttpClient.PostAsync(url, content, cts.Token);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
        catch (HttpRequestException ex)
        {
            throw new Exception($"HTTP POST请求失败: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new Exception($"POST请求超时: {url}", ex);
        }
    }

    /// <summary>
    /// 发送GET请求并反序列化为对象
    /// </summary>
    public static async Task<T?> GetAsync<T>(string url, Dictionary<string, string> parameters = null, int timeout = 30)
    {
        var response = await GetAsync(url, parameters, timeout);
        return JsonConvert.DeserializeObject<T>(response);
    }

    /// <summary>
    /// 发送POST请求并反序列化为对象
    /// </summary>
    public static async Task<T?> PostAsync<T>(string url, string jsonContent, int timeout = 30)
    {
        var response = await PostAsync(url, jsonContent, timeout);
        return JsonConvert.DeserializeObject<T>(response);
    }
}