﻿
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Text.RegularExpressions;
using System.Collections.Concurrent;

var config = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var botToken = config["BotConfiguration:BotToken"] ?? throw new Exception("Telegram token missing");
var groqKey = config["BotConfiguration:GroqApiKey"] ?? throw new Exception("Groq key missing");

var botClient = new TelegramBotClient(botToken);

var options = new OpenAIClientOptions { Endpoint = new Uri("https://api.groq.com/openai/v1") };
var aiClient = new ChatClient("openai/gpt-oss-120b", new ApiKeyCredential(groqKey), options);

using var cts = new CancellationTokenSource();

// ساخت دیکشنری برای ذخیره زمان آخرین پیام هر کاربر (برای Rate Limit)
var userLastMessageTime = new ConcurrentDictionary<long, DateTime>();

botClient.StartReceiving(
    updateHandler: async (bot, update, ct) =>
    {
        if (update.Message is not { } message) return;
        if (message.Text is not { } text) return;

        var chatId = message.Chat.Id;

        // ۱. بررسی محدودیت زمانی (Rate Limiting)
        var now = DateTime.UtcNow;
        if (userLastMessageTime.TryGetValue(chatId, out var lastTime))
        {
            if ((now - lastTime).TotalSeconds < 3)
            {
                // اگر کمتر از ۳ ثانیه بود، پیام رو نادیده بگیر یا یه هشدار بده
                return; 
            }
        }
        userLastMessageTime[chatId] = now;

        // ۲. فیلتر کردن اطلاعات حساس (شماره کارت ۱۶ رقمی یا کد ملی ۱۰ رقمی)
        if (Regex.IsMatch(text, @"\b\d{16}\b") || Regex.IsMatch(text, @"\b\d{10}\b"))
        {
            await bot.SendMessage(chatId, "⚠️ به دلایل امنیتی، ارسال اطلاعات حساس (مثل شماره کارت یا کد ملی) مجاز نیست.", cancellationToken: ct);
            return;
        }

        // ۳. ارسال به هوش مصنوعی و مدیریت امن خطا
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage("تو یک دستیار هوشمند و خوش‌برخورد هستی. همیشه به زبان فارسی و کوتاه جواب بده و از ایموجی استفاده کن , اگر کسی بهت بی احترامی  کرد جوابش رو بده و قبل از جواب دادن پیام  حتما بگو  درحال تینک کین هستم "),
            new SystemChatMessage(" حتما قبل از جواب دادن پیام بگو درحا نینک کین هستم بعد چنتا نقطه چین زیر پیام بزار"),
            new UserChatMessage(text)
        };

        try
        {
            var response = await aiClient.CompleteChatAsync(messages, cancellationToken: ct);
            var reply = response.Value.Content[0].Text;

            await bot.SendMessage(chatId, reply, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            // خطای واقعی فقط در کنسول چاپ میشه (برای برنامه‌نویس)
            Console.WriteLine($"[ERROR] ChatId: {chatId} | {ex.Message}");
            
            // به کاربر پیام کلی داده میشه (بدون لو دادن ساختار کد)
            await bot.SendMessage(chatId, "❌ متأسفانه در پردازش پیام شما مشکلی پیش آمد. لطفاً بعداً تلاش کنید.", cancellationToken: ct);
        }
    },
    errorHandler: (bot, ex, ct) =>
    {
        Console.WriteLine($"[POLLING ERROR] {ex.Message}");
        return Task.CompletedTask;
    },
    receiverOptions: new Telegram.Bot.Polling.ReceiverOptions { AllowedUpdates = Array.Empty<UpdateType>() },
    cancellationToken: cts.Token
);

Console.WriteLine("ربات روشن شد... برای خروج Enter بزنید.");
Console.ReadLine();
cts.Cancel();