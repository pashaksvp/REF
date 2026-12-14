using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ReverseGanttChart.Tests.Infrastructure;

/// <summary>
/// Сервисы проекта возвращают IActionResult с анонимными объектами внутри.
/// Анонимные типы недоступны из другой сборки, поэтому тесты читают ответ так же,
/// как его увидит клиент API: сериализуют в JSON и обращаются к полям по имени.
/// </summary>
public static class ActionResultReader
{
    public static JsonElement ReadOk(IActionResult result)
    {
        var ok = Assert.IsType<OkObjectResult>(result);
        return JsonSerializer.SerializeToElement(ok.Value);
    }
}
