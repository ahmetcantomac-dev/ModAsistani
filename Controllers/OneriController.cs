using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net; 

namespace ModAsistaniAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OneriController : ControllerBase
    {
        private readonly string? _apiKey;

        public OneriController(IConfiguration configuration)
        {
            _apiKey = configuration["GeminiApiKey"];
        }

        [HttpPost]
        public async Task<IActionResult> OneriGetir([FromBody] MoodModel model)
        {
            // --- LOGLAMA BAŞLANGICI ---
            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine($"🚀 İSTEK GELDİ! Ruh Hali: {model.RuhHali}");
            
            if (string.IsNullOrEmpty(_apiKey))
            {
                Console.WriteLine("❌ HATA: API Key appsettings.json dosyasında yok!");
                return StatusCode(500, "API Anahtarı bulunamadı.");
            }

            using var client = new HttpClient();
            // Gemini 2.5 Flash modelini kullanıyoruz
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}";

            var prompt = $@"
                Sen çok yetenekli, Türk kültürüne de hakim bir eğlence asistanısın.
                Kullanıcının modu şu: '{model.RuhHali}'.
                
                Buna en uygun:
                1. 2 Tane Film Önerisi (Biri mutlaka Türk filmi olsun)
                2. 1 Tane Video Oyunu
                3. 1 Tane Müzik/Şarkı

                Cevabı SADECE şu JSON formatında ver, sakın başka yazı yazma:
                {{
                    ""oneriler"": [
                        {{ ""tur"": ""Film"", ""isim"": ""Film Adı"", ""emoji"": ""🎬"", ""neden"": ""Kısaca neden bu moda uygun?"" }},
                        {{ ""tur"": ""Film"", ""isim"": ""Film Adı"", ""emoji"": ""🎬"", ""neden"": ""Kısaca neden bu moda uygun?"" }},
                        {{ ""tur"": ""Oyun"", ""isim"": ""Oyun Adı"", ""emoji"": ""🎮"", ""neden"": ""Kısaca neden bu moda uygun?"" }},
                        {{ ""tur"": ""Müzik"", ""isim"": ""Şarkı Adı"", ""emoji"": ""🎵"", ""neden"": ""Kısaca neden bu moda uygun?"" }}
                    ]
                }}
            ";

            var requestBody = new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } }
            };

            // --- RETRY LOGIC (YENİDEN DENEME MEKANİZMASI) ---
            int denemeSayisi = 0;
            int maxDeneme = 3; 

            while (denemeSayisi < maxDeneme)
            {
                try
                {
                    denemeSayisi++;
                    if (denemeSayisi > 1) Console.WriteLine($"🔄 Google yoğun, tekrar deneniyor... ({denemeSayisi}/{maxDeneme})");

                    var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
                    var response = await client.PostAsync(url, jsonContent);

                    // 503 HATASI (SERVİS YOK) ALIRSAK:
                    if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                    {
                        Console.WriteLine("⚠️ Google sunucuları aşırı yoğun! 2 saniye bekleyip tekrar deneyeceğim...");
                        await Task.Delay(2000); 
                        continue; 
                    }

                    // BAŞKA HATA VARSA:
                    if (!response.IsSuccessStatusCode)
                    {
                        var errorMsg = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"❌ GOOGLE HATASI: {response.StatusCode}");
                        return StatusCode((int)response.StatusCode, "Google Hatası: " + errorMsg);
                    }

                    // BAŞARILIYSA:
                    var responseString = await response.Content.ReadAsStringAsync();
                    Console.WriteLine("✅ BAŞARILI! Cevap alındı.");

                    var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseString);
                    var temizMetin = geminiResponse?.Candidates?[0]?.Content?.Parts?[0]?.Text;

                    if (!string.IsNullOrEmpty(temizMetin))
                    {
                        temizMetin = temizMetin.Replace("```json", "").Replace("```", "").Trim();
                    }
                    
                    Console.WriteLine("📦 Cevap Frontend'e gönderiliyor...");
                    return Ok(new { sonuc = temizMetin });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"💥 KRİTİK HATA: {ex.Message}");
                    return StatusCode(500, "Sunucu Hatası: " + ex.Message);
                }
            }

            return StatusCode(503, "Google sunucuları şu an cevap veremiyor, lütfen az sonra tekrar dene.");
        }
    }

    // --- MODELLER ---
    public class MoodModel { public string RuhHali { get; set; } = ""; }
    public class GeminiResponse { [JsonPropertyName("candidates")] public Candidate[]? Candidates { get; set; } }
    public class Candidate { [JsonPropertyName("content")] public Content? Content { get; set; } }
    public class Content { [JsonPropertyName("parts")] public Part[]? Parts { get; set; } }
    public class Part { [JsonPropertyName("text")] public string? Text { get; set; } }
}