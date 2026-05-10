using System.Diagnostics;
using Azure.Core;
using ContextReloaded.Models;
using ContextReloaded.Persistence.Entities;
using ContextReloaded.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContextReloaded.Controllers;

public class HomeController(FileService fileService, RagServices ragServices) : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Chat()
    {
        return View();
    }
    [HttpPost]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        var answer = await ragServices.ChatAsync(request, cancellationToken);

        return Json(new
        {
            answer,
            history =
            request.History
            .Append(new ChatMessage
            {
                Role = "user",
                Content = request.Question
            }).Append(new ChatMessage
            {
                Role = "assistant",
                Content = answer
            }).ToList()
        });
    }

    public IActionResult UploadFile()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> UploadFile(IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0) return BadRequest();
        await fileService.HandleFileAsync(file, cancellationToken);
        return Json(new { message = "File Has been Uploaded" });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}