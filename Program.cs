
using System.Text.Json;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var http = new HttpClient();

// البحث عن مدينة في قاعدة بيانات المدن العالمية
async Task<Place?> FindPlace(string search)
{
    string url =
        "https://geocoding-api.open-meteo.com/v1/search?name="
        + Uri.EscapeDataString(search)
        + "&count=5&language=en&format=json";

    using var response = await http.GetAsync(url);

    if (!response.IsSuccessStatusCode)
        return null;

    using var document = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    if (!document.RootElement.TryGetProperty(
        "results", out var results))
        return null;

    if (results.GetArrayLength() == 0)
        return null;

    var item = results[0];

    string name = item.GetProperty("name").GetString()!;
    string country = item.GetProperty("country").GetString()!;
    string timezone = item.GetProperty("timezone").GetString()!;

    return new Place(name, country, timezone);
}

// الصفحة الرئيسية
app.MapGet("/", () => Results.Content("""
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>World Clock</title>

<style>
body {
    font-family: Arial;
    background: #101827;
    color: white;
    padding: 25px;
    margin: 0;
}

.container {
    max-width: 850px;
    margin: auto;
}

h1 {
    text-align: center;
    color: #55d6b0;
}

.subtitle {
    text-align: center;
    color: #aaa;
}

.card {
    background: #1e293b;
    padding: 22px;
    border-radius: 15px;
    margin-top: 20px;
}

input, button {
    width: 100%;
    box-sizing: border-box;
    padding: 13px;
    margin-top: 10px;
    border-radius: 8px;
    border: none;
    font-size: 16px;
}

input {
    background: #334155;
    color: white;
}

button {
    background: #16a085;
    color: white;
    cursor: pointer;
    font-weight: bold;
}

button:hover {
    background: #11836d;
}

.result {
    display: none;
    margin-top: 20px;
}

.time-box {
    background: #26374d;
    padding: 20px;
    margin-top: 12px;
    border-radius: 12px;
    text-align: center;
}

.time {
    font-size: 30px;
    color: #55d6b0;
    margin: 12px;
    direction: ltr;
}

.difference {
    background: #145747;
    padding: 20px;
    border-radius: 12px;
    text-align: center;
    margin-top: 15px;
    font-size: 19px;
}

#message {
    color: #ffb4a2;
    text-align: center;
}
</style>
</head>

<body>

<div class="container">

<h1>🌍 WORLD CLOCK</h1>
<p class="subtitle">
اعرف الوقت في أي مدينة حول العالم
</p>

<div class="card">

<h2>📍 مدينتك الحالية</h2>

<input id="fromCity"
placeholder="اسم مدينتك - مثال: Luxor"
value="Luxor">

<input id="fromCountry"
placeholder="بلدك - مثال: Egypt"
value="Egypt">

<h2>🌎 المدينة الأخرى</h2>

<input id="toCity"
placeholder="المدينة التي تبحث عنها - مثال: Tokyo">

<input id="toCountry"
placeholder="الدولة - مثال: Japan">

<button id="searchButton" onclick="compareTime()">
اعرف فرق التوقيت
</button>

<p id="message"></p>

</div>

<div class="result" id="result">

<div class="card">

<h2>الوقت في مدينتك</h2>
<div class="time-box">
<h3 id="fromName"></h3>
<div class="time" id="fromTime"></div>
<p id="fromDate"></p>
</div>

<h2>الوقت في المدينة الأخرى</h2>
<div class="time-box">
<h3 id="toName"></h3>
<div class="time" id="toTime"></div>
<p id="toDate"></p>
</div>

<div class="difference">
<h3>فرق التوقيت</h3>
<p id="difference"></p>
</div>

</div>
</div>

</div>

<script>

async function compareTime() {

    const fromCity =
        document.getElementById('fromCity').value.trim();

    const fromCountry =
        document.getElementById('fromCountry').value.trim();

    const toCity =
        document.getElementById('toCity').value.trim();

    const toCountry =
        document.getElementById('toCountry').value.trim();

    const message = document.getElementById('message');
    const button = document.getElementById('searchButton');

    if (!fromCity || !fromCountry ||
        !toCity || !toCountry) {
        message.textContent = 'من فضلك اكتب بيانات المدينتين والدولتين';
        return;
    }

    button.disabled = true;
    button.textContent = 'جاري البحث...';
    message.textContent = '';

    try {

        const url =
            `/api/compare?fromCity=${encodeURIComponent(fromCity)}` +
            `&fromCountry=${encodeURIComponent(fromCountry)}` +
            `&toCity=${encodeURIComponent(toCity)}` +
            `&toCountry=${encodeURIComponent(toCountry)}`;

        const response = await fetch(url);
        const data = await response.json();

        if (!response.ok) {
            throw new Error(data.message || 'حدث خطأ أثناء البحث');
        }

        document.getElementById('fromName').textContent =
            data.from.city + ' - ' + data.from.country;

        document.getElementById('toName').textContent =
            data.to.city + ' - ' + data.to.country;

        document.getElementById('fromTime').textContent =
            data.from.time;

        document.getElementById('toTime').textContent =
            data.to.time;

        document.getElementById('fromDate').textContent =
            data.from.date;

        document.getElementById('toDate').textContent =
            data.to.date;

        document.getElementById('difference').textContent =
            data.difference;

        document.getElementById('result').style.display = 'block';

    }
    catch (error) {
        message.textContent = error.message;
        document.getElementById('result').style.display = 'none';
    }
    finally {
        button.disabled = false;
        button.textContent = 'اعرف فرق التوقيت';
    }
}

</script>

</body>
</html>
""", "text/html; charset=utf-8"));

// مقارنة توقيت المدينتين
app.MapGet("/api/compare", async (
    string fromCity,
    string fromCountry,
    string toCity,
    string toCountry) =>
{
    try
    {
        var from = await FindPlace($"{fromCity}, {fromCountry}");
        var to = await FindPlace($"{toCity}, {toCountry}");

        if (from == null || to == null)
        {
            return Results.NotFound(new
            {
                message = "لم نعثر على إحدى المدينتين. تأكد من كتابة الاسم والدولة بشكل صحيح."
            });
        }

        var fromZone =
            TimeZoneInfo.FindSystemTimeZoneById(from.Timezone);

        var toZone =
            TimeZoneInfo.FindSystemTimeZoneById(to.Timezone);

        // الوقت العالمي الحالي
        DateTimeOffset utcNow = DateTimeOffset.UtcNow;

        // تحويل الوقت إلى توقيت المدينتين
        DateTimeOffset fromTime =
            TimeZoneInfo.ConvertTime(utcNow, fromZone);

        DateTimeOffset toTime =
            TimeZoneInfo.ConvertTime(utcNow, toZone);

        // حساب فرق التوقيت بالدقائق
        int differenceMinutes =
            (int)(toTime.Offset - fromTime.Offset).TotalMinutes;

        int hours = Math.Abs(differenceMinutes) / 60;
        int minutes = Math.Abs(differenceMinutes) % 60;

        string difference;

        if (differenceMinutes == 0)
        {
            difference = "المدينتان على نفس التوقيت";
        }
        else
        {
            string direction = differenceMinutes > 0
                ? "متقدمة عن مدينتك"
                : "متأخرة عن مدينتك";

            difference =
                $"{to.Name} {direction} بـ {hours} ساعة و {minutes} دقيقة";
        }

        var culture = new CultureInfo("ar-EG");

        return Results.Ok(new
        {
            from = new
            {
                city = from.Name,
                country = from.Country,
                time = fromTime.ToString("hh:mm:ss tt", culture),
                date = fromTime.ToString("dddd، dd MMMM yyyy", culture)
            },

            to = new
            {
                city = to.Name,
                country = to.Country,
                time = toTime.ToString("hh:mm:ss tt", culture),
                date = toTime.ToString("dddd، dd MMMM yyyy", culture)
            },

            difference = difference,
            differenceMinutes = Math.Abs(differenceMinutes)
        });
    }
    catch (TimeZoneNotFoundException)
    {
        return Results.Problem(
            "تعذر العثور على بيانات المنطقة الزمنية لهذه المدينة.");
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            "تعذر الاتصال بخدمة البحث. تأكد من اتصال الإنترنت.");
    }
});

app.Run();

record Place(string Name, string Country, string Timezone);
