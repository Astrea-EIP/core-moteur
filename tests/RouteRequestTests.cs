using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AstreaEngine;
using Xunit;

namespace AstreaEngineTests
{
    public class RouteRequestTests
    {
        // GraphHopper ignores "ch.disable" sent as a string and then looks for a CH preparation
        // that does not exist for the custom profiles: every route fails.
        [Theory]
        [InlineData("{\"profile\":\"wheelchair\"}", JsonValueKind.True)]
        [InlineData("null", JsonValueKind.False)]
        public async Task RouteRequestSendsChDisableAsABoolean(string userJson, JsonValueKind expected)
        {
            var body = await CaptureRouteBodyAsync(userJson);

            Assert.Equal(expected, body["ch.disable"]!.GetValue<JsonElement>().ValueKind);
        }

        private static async Task<JsonNode> CaptureRouteBodyAsync(string userJson)
        {
            var port = FreePort();
            using var server = new HttpListener();
            server.Prefixes.Add($"http://127.0.0.1:{port}/");
            server.Start();

            var received = Task.Run(async () =>
            {
                var context = await server.GetContextAsync();
                using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                var requestBody = await reader.ReadToEndAsync();
                var response = Encoding.UTF8.GetBytes("{\"paths\":[{\"points\":{\"coordinates\":[[-1.55,47.21],[-1.54,47.22]]}}]}");
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(response);
                context.Response.Close();
                return requestBody;
            });

            await Routes.RouteAsync($"http://127.0.0.1:{port}", new List<string> { "47.21,-1.55", "47.22,-1.54" }, userJson);

            // The body is serialised then parsed back, so every value is a JsonElement.
            return JsonNode.Parse(await received)!;
        }

        private static int FreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }
    }
}
