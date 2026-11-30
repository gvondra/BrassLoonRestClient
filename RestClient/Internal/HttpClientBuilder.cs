using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace BrassLoon.RestClient.Internal
{
    internal static class HttpClientBuilder
    {
        private static readonly TimeSpan _defaultTimout = TimeSpan.FromMinutes(5);
        private static readonly ConcurrentDictionary<double, HttpClient> _httpClients = new ConcurrentDictionary<double, HttpClient>();

        public static HttpClient Get(TimeSpan? timeout = null)
        {
            if (!timeout.HasValue || timeout.Value.Equals(TimeSpan.Zero))
                timeout = _defaultTimout;
            HttpClient httpClient;
            if (!_httpClients.TryGetValue(timeout.Value.TotalMilliseconds, out httpClient))
            {
                lock (_httpClients)
                {
                    if (!_httpClients.TryGetValue(timeout.Value.TotalMilliseconds, out httpClient))
                    {
                        httpClient = Create(timeout.Value);
                        _httpClients[timeout.Value.TotalMilliseconds] = httpClient;
                    }
                }
            }
            return httpClient;
        }

        public static IEnumerable<HttpClient> GetEnumerator()
        {
            List<HttpClient> result;
            lock (_httpClients)
            {
                result = _httpClients.Select(i => i.Value).ToList();
            }
            return result;
        }

        public static HttpClient Create(TimeSpan timeout)
            => Create(timeout, DefaultClientHandler());

        public static HttpClient Create(TimeSpan timeout, HttpClientHandler handler)
            => new HttpClient(handler) { Timeout = timeout };

        public static HttpClientHandler DefaultClientHandler()
        {
            return new HttpClientHandler()
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
                PreAuthenticate = true,
                UseCookies = false,
                UseDefaultCredentials = false
            };
        }

        internal static void ClearCache()
        {
            lock (_httpClients)
            {
                while (!_httpClients.IsEmpty)
                {
                    KeyValuePair<double, HttpClient> keyValuePair = _httpClients.First();
                    if (_httpClients.TryRemove(keyValuePair.Key, out HttpClient httpClient))
                    {
                        httpClient.Dispose();
                    }
                }
            }
        }
    }
}
