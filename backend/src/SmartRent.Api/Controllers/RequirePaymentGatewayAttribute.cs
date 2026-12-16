using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using SmartRent.Infrastructure.Payments;

namespace SmartRent.Api.Controllers;

/// <summary>
/// api-design mục 9.2: <c>PaymentGateway:Mode</c> = <c>Off</c> thì endpoint cổng giả lập và <c>POST /payments/ipn</c> trả
/// 404 như không tồn tại (security-design mục 9 điều 21). Là resource filter nên chạy trước model binding và kiểm tra body:
/// cổng tắt thì không trả 400 vì body sai.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePaymentGatewayAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var options = context.HttpContext.RequestServices.GetRequiredService<IOptions<PaymentGatewayOptions>>().Value;

        if (!options.IsEnabled)
        {
            context.Result = new NotFoundResult();
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
