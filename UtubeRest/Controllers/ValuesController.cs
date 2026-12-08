using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using UtubeRest.Service;

namespace UtubeRest.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ValuesController : ControllerBase
    {
        private readonly YtService _ytService;
        public ValuesController(YtService ytService)
        {
            _ytService = ytService;
        }

        // GET: api/<ValuesController>
        [HttpGet]
        public async Task<AvYtManifest> Get()
        {
            var ffMpegVersionCommmand = "ffmpeg -version";

            var cookiesParam = _ytService.GetCookiesParameterPublic();

            var ytDlpDownloadCommand = $"yt-dlp -f 18 {cookiesParam} https://www.youtube.com/watch?v=1LUvA2GibSY".Trim();

            var ffmepegVersion = await YtService.RunUnixCommandAsync(ffMpegVersionCommmand);
            var ytDlpVersion = await YtService.RunUnixCommandAsync("yt-dlp --version");

            var avManifest = await _ytService.GetAvManifestAsync("https://www.youtube.com/watch?v=5_c_lL3G-Qo");

            using var outputStream = new MemoryStream();
            using var errorStream = new MemoryStream();

            using var outputStreamWriter = new StreamWriter(outputStream, Encoding.UTF8);
            using var errorStreamWriter = new StreamWriter(errorStream, Encoding.UTF8);

            var ytDlpVideoManifestCommand = $"yt-dlp {cookiesParam} https://www.youtube.com/watch?v=6n3pFFPSlW4 --dump-json".Trim();
            await YtService.RunUnixCommandAsync(ytDlpVideoManifestCommand, outputStreamWriter, errorStreamWriter);

            outputStream.Position = 0;
            errorStream.Position = 0;

            var ytManifestObject = await JsonSerializer.DeserializeAsync<AvYtManifest>(outputStream);

            return avManifest;
        }
    }
}
