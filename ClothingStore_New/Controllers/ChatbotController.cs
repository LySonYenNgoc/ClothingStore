using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Models.ViewModels;
using ClothingStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatbotController(
    GeminiChatbotService chatbotService,
    ICurrentCustomerService currentCustomerService,
    StoreDbContext dbContext,
    ILogger<ChatbotController> logger) : ControllerBase
{
    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Ok(new ChatResponse { Success = false, Reply = "Tin nhắn không được để trống." });
        }

        try
        {
            var mode = string.Equals(request.Mode, "admin", StringComparison.OrdinalIgnoreCase)
                ? "admin"
                : "ai";
            var userId = currentCustomerService.GetUserId();
            ChatSession? session = null;

            if (userId.HasValue)
            {
                session = await GetOrCreateSessionAsync(userId.Value);
                await SaveMessageAsync(session.SessionID, request.Message.Trim(), isFromUser: true);

                // Chỉ bỏ qua Gemini khi người dùng đang ở chế độ Chat với người bán.
                // Nếu bấm lại Chat AI thì vẫn phải gọi Gemini, dù session trước đó từng chờ Admin.
                if (mode == "admin" && ChatStateManager.IsWaitingForHuman(session.SessionID))
                {
                    ChatStateManager.MarkAsUnread(session.SessionID);
                    return Ok(new ChatResponse { Success = true, Reply = string.Empty });
                }
            }

            // Nếu chưa chuyển sang người bán, chatbot sẽ gọi Gemini để tư vấn sản phẩm.
            var reply = await chatbotService.GetChatResponseAsync(request.Message.Trim(), request.ProductId, userId);

            if (session is not null)
            {
                await SaveMessageAsync(session.SessionID, reply, isFromUser: false);
            }

            return Ok(new ChatResponse { Success = true, Reply = reply });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to process chatbot message.");
            return Ok(new ChatResponse
            {
                Success = false,
                Reply = "Hệ thống chat đang bận, bạn vui lòng thử lại sau giây lát nhé."
            });
        }
    }

    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] string? mode = null)
    {
        var userId = currentCustomerService.GetUserId();
        if (!userId.HasValue)
        {
            return Ok(new { success = true, isWaitingForHuman = false, messages = Array.Empty<object>() });
        }

        var session = await dbContext.ChatSessions
            .AsNoTracking()
            .Where(x => x.UserId == userId.Value && x.EndedAt == null)
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync();

        if (session is null)
        {
            return Ok(new { success = true, isWaitingForHuman = false, messages = Array.Empty<object>() });
        }

        var messagesQuery = dbContext.ChatMessages
            .AsNoTracking()
            .Where(x => x.SessionID == session.SessionID);
        var isWaitingForHuman = ChatStateManager.IsWaitingForHuman(session.SessionID);

        if (string.Equals(mode, "admin", StringComparison.OrdinalIgnoreCase))
        {
            // Chat AI và Chat Admin đang dùng chung bảng ChatMessages.
            // Khi mở Chat Admin, chỉ lấy tin nhắn từ lúc khách yêu cầu gặp người bán
            // để không hiển thị lại các câu trả lời AI cũ.
            var requestedAt = ChatStateManager.GetHumanRequestedAt(session.SessionID);
            if (requestedAt.HasValue)
            {
                messagesQuery = messagesQuery.Where(x => x.Timestamp >= requestedAt.Value);
            }
            else
            {
                messagesQuery = messagesQuery.Where(x => false);
            }
        }

        var rawMessages = await messagesQuery
            .OrderBy(x => x.Timestamp)
            .ToListAsync();

        var messages = rawMessages.Select(x => new
        {
            isFromUser = x.IsFromUser,
            isFromAdmin = !x.IsFromUser && isWaitingForHuman,
            content = x.Content,
            time = x.Timestamp.ToLocalTime().ToString("HH:mm"),
            date = x.Timestamp.ToLocalTime().ToString("yyyy-MM-dd")
        });

        return Ok(new
        {
            success = true,
            isWaitingForHuman,
            messages
        });
    }

    [HttpGet("product-detail")]
    public async Task<IActionResult> ProductDetail([FromQuery] string? slug = null, [FromQuery] int? productId = null)
    {
        if (string.IsNullOrWhiteSpace(slug) && !productId.HasValue)
        {
            return BadRequest(new { success = false, message = "Thiếu thông tin sản phẩm." });
        }

        slug = NormalizeProductSlug(slug);

        var product = await dbContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.DiscountProgram)
            .Include(x => x.ProductVariants.Where(v => v.IsActive))
                .ThenInclude(x => x.Color)
            .Include(x => x.ProductVariants.Where(v => v.IsActive))
                .ThenInclude(x => x.Size)
            .Include(x => x.ProductVariants.Where(v => v.IsActive))
                .ThenInclude(x => x.ProductImages.OrderBy(i => i.DisplayOrder))
            .Where(x => x.IsActive
                && ((productId.HasValue && x.ProductID == productId.Value)
                    || (!string.IsNullOrWhiteSpace(slug) && x.Slug == slug)))
            .FirstOrDefaultAsync();

        if (product is null)
        {
            return NotFound(new { success = false, message = "Không tìm thấy sản phẩm." });
        }

        var activeVariants = product.ProductVariants
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.AvailableStock > 0)
            .ThenBy(x => x.EffectivePrice)
            .ToList();
        var defaultVariant = activeVariants.FirstOrDefault();
        var image = product.ThumbnailUrl
            ?? defaultVariant?.ProductImages.OrderBy(x => x.DisplayOrder).FirstOrDefault()?.ImageURL
            ?? "/images/placeholder.jpg";
        var colors = activeVariants
            .Select(x => x.Color.ColorName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var sizes = activeVariants
            .OrderBy(x => x.Size.SortOrder)
            .Select(x => x.Size.SizeCode)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var minPrice = activeVariants.Count > 0 ? activeVariants.Min(x => x.EffectivePrice) : 0;
        var originalMinPrice = activeVariants.Count > 0 ? activeVariants.Min(x => x.SellingPrice) : minPrice;

        return Ok(new
        {
            success = true,
            product = new
            {
                id = product.ProductID,
                name = product.ProductName,
                category = product.Category.CategoryName,
                image,
                price = $"{minPrice:N0}đ",
                oldPrice = originalMinPrice > minPrice ? $"{originalMinPrice:N0}đ" : "",
                url = Url.Action("ProductBySlug", "Home", new { slug = product.Slug }) ?? $"/Products/Details/{product.Slug}",
                description = TrimDescription(product.Description),
                material = product.Material,
                fitType = product.FitType,
                gender = product.Gender,
                colors,
                sizes,
                hasStock = activeVariants.Any(x => x.AvailableStock > 0),
                isBestSeller = product.IsBestSeller
            }
        });
    }

    [HttpPost("request-human")]
    public async Task<IActionResult> RequestHuman()
    {
        var userId = currentCustomerService.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(new { success = false, message = "Bạn vui lòng đăng nhập để chat với người bán." });
        }

        var session = await GetOrCreateSessionAsync(userId.Value);

        // Không thêm cột mới vào DB để tránh phải migration ngay.
        // Trạng thái chờ người bán được giữ trong memory giống module chatbox gốc.
        ChatStateManager.MarkWaitingForHuman(session.SessionID);
        ChatStateManager.MarkAsUnread(session.SessionID);

        return Ok(new { success = true, message = "Đã gửi yêu cầu kết nối với người bán." });
    }

    private async Task<ChatSession> GetOrCreateSessionAsync(int userId)
    {
        var session = await dbContext.ChatSessions
            .Where(x => x.UserId == userId && x.EndedAt == null)
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync();

        if (session is not null)
        {
            return session;
        }

        session = new ChatSession
        {
            UserId = userId,
            StartedAt = DateTime.UtcNow
        };

        dbContext.ChatSessions.Add(session);
        await dbContext.SaveChangesAsync();
        return session;
    }

    private async Task SaveMessageAsync(int sessionId, string content, bool isFromUser)
    {
        dbContext.ChatMessages.Add(new ChatMessage
        {
            SessionID = sessionId,
            Content = content,
            IsFromUser = isFromUser,
            Timestamp = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();
    }

    private static string? NormalizeProductSlug(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absoluteUri))
            trimmed = absoluteUri.AbsolutePath;

        trimmed = trimmed.Trim('/');
        const string routePrefix = "Products/Details/";
        if (trimmed.StartsWith(routePrefix, StringComparison.OrdinalIgnoreCase))
            return trimmed[routePrefix.Length..].Trim('/');

        return trimmed;
    }

    private static string TrimDescription(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Sản phẩm thời trang của WearWhatever, phù hợp để phối đồ hằng ngày.";

        var text = value.Trim();
        return text.Length <= 180 ? text : $"{text[..180]}...";
    }
}
