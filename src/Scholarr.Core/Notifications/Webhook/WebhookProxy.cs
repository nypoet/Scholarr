using System;
using System.Net.Http;
using System.Text;
using Scholarr.Common.ApiNames;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Common.Serializer;

namespace Scholarr.Core.Notifications.Webhook
{
    public interface IWebhookProxy
    {
        void SendWebhook(WebhookPayload payload, WebhookSettings settings);
    }

    public class WebhookProxy : IWebhookProxy
    {
        private readonly IHttpClient _httpClient;

        public WebhookProxy(IHttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // The payloads are written with Readarr's names
        private static string Json(WebhookPayload body, WebhookSettings settings)
        {
            var json = body.ToJson();

            return settings.Names == (int)WebhookNames.Readarr
                ? json
                : Encoding.UTF8.GetString(NameTranslator.ToV2.Json(Encoding.UTF8.GetBytes(json)));
        }

        public void SendWebhook(WebhookPayload body, WebhookSettings settings)
        {
            try
            {
                var request = new HttpRequestBuilder(settings.Url)
                    .Accept(HttpAccept.Json)
                    .Build();

                request.Method = settings.Method switch
                {
                    (int)WebhookMethod.POST => HttpMethod.Post,
                    (int)WebhookMethod.PUT => HttpMethod.Put,
                    _ => throw new ArgumentOutOfRangeException($"Invalid Webhook method {settings.Method}")
                };

                request.Headers.ContentType = "application/json";
                request.SetContent(Json(body, settings));

                if (settings.Username.IsNotNullOrWhiteSpace() || settings.Password.IsNotNullOrWhiteSpace())
                {
                    request.Credentials = new BasicNetworkCredential(settings.Username, settings.Password);
                }

                _httpClient.Execute(request);
            }
            catch (HttpException ex)
            {
                throw new WebhookException("Unable to post to webhook: {0}", ex, ex.Message);
            }
        }
    }
}
