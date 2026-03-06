using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TaskReminderApp.Data;

[Authorize]
public class TasksController : Controller
{
    private readonly ApplicationDbContext _context;

    public TasksController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>Normalize status for API: Pending -> To Do, Completed -> Done.</summary>
    private static string NormalizeStatus(string status)
    {
        if (string.IsNullOrEmpty(status)) return "To Do";
        if (status == "Pending") return "To Do";
        if (status == "Completed") return "Done";
        return status;
    }

    public IActionResult MyTasks()
    {
        var userId = GetUserId();
        var tasks = _context.Tasks
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.DueDate)
            .ToList();

        return View(tasks);
    }

    /// <summary>All tasks page: filter by status/priority, sort by due date.</summary>
    [HttpGet]
    public IActionResult AllTasks(string? status, string? priority, string? sort = "dueDate_asc")
    {
        var userId = GetUserId();
        
        // Step 1: Start query for user tasks
        var query = _context.Tasks.Where(t => t.UserId == userId);

        // Step 2: Apply priority filter
        if (!string.IsNullOrWhiteSpace(priority) && priority != "All")
            query = query.Where(t => t.Priority == priority);

        // Step 3: Move to memory for status filter & sorting
        var tasks = query.AsEnumerable();  // <-- this brings the data into memory

        // Step 4: Apply status filter in memory
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
            tasks = tasks.Where(t => NormalizeStatus(t.Status) == status);

        // Step 5: Apply sorting
        tasks = sort switch
        {
            "dueDate_desc" => tasks.OrderByDescending(t => t.DueDate),
            "status_asc" => tasks.OrderBy(t => NormalizeStatus(t.Status)),
            "status_desc" => tasks.OrderByDescending(t => NormalizeStatus(t.Status)),
            _ => tasks.OrderBy(t => t.DueDate), // default ascending
        };

        // Step 6: Convert to List and pass filters to View
        var taskList = tasks.ToList();
        ViewBag.StatusFilter = status ?? "All";
        ViewBag.PriorityFilter = priority ?? "All";
        ViewBag.Sort = sort ?? "dueDate_asc";

        return View(taskList);
    }

    [HttpGet]
    public IActionResult GetTasks()
    {
        var userId = GetUserId();
        var tasks = _context.Tasks
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.DueDate)
            .ToList();

        return Json(tasks.Select(t => new
        {
            t.Id,
            t.Title,
            t.Description,
            DueDate = t.DueDate.ToString("yyyy-MM-dd"),
            Status = NormalizeStatus(t.Status),
            t.Priority,
            CreatedAt = t.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            UpdatedAt = t.UpdatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ")
        }));
    }

    [HttpPost]
    public IActionResult Create(TaskItem task)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        task.UserId = userId;
        task.CreatedAt = DateTime.UtcNow;
        task.UpdatedAt = DateTime.UtcNow;
        if (string.IsNullOrWhiteSpace(task.Priority)) task.Priority = "Medium";
        task.Status = task.Status switch { "Pending" => "To Do", "Completed" => "Done", _ => task.Status };

        if (!ModelState.IsValid)
            return Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                ? (IActionResult)Json(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) })
                : RedirectToAction("MyTasks");

        _context.Tasks.Add(task);
        _context.SaveChanges();

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { success = true, task = TaskToJson(task) });

        return RedirectToAction("MyTasks");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var userId = GetUserId();
        var task = _context.Tasks.Find(id);

        if (task == null || task.UserId != userId)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = "Task not found" });
            return RedirectToAction("MyTasks");
        }

        _context.Tasks.Remove(task);
        _context.SaveChanges();

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { success = true });

        return RedirectToAction("MyTasks");
    }

    [HttpPost]
    public IActionResult Edit(TaskItem updatedTask)
    {
        var userId = GetUserId();
        var task = _context.Tasks.Find(updatedTask.Id);

        if (task == null || task.UserId != userId)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = "Task not found" });
            return RedirectToAction("MyTasks");
        }

        if (!ModelState.IsValid)
            return Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                ? (IActionResult)Json(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) })
                : RedirectToAction("MyTasks");

        task.Title = updatedTask.Title;
        task.Description = updatedTask.Description;
        task.DueDate = updatedTask.DueDate;
        task.Priority = string.IsNullOrWhiteSpace(updatedTask.Priority) ? "Medium" : updatedTask.Priority;
        task.Status = updatedTask.Status switch { "Pending" => "To Do", "Completed" => "Done", _ => updatedTask.Status };
        task.UpdatedAt = DateTime.UtcNow;

        _context.SaveChanges();

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { success = true, task = TaskToJson(task) });

        return RedirectToAction("MyTasks");
    }

    [HttpPost]
    public IActionResult ToggleStatus(int id)
    {
        var userId = GetUserId();
        var task = _context.Tasks.Find(id);

        if (task == null || task.UserId != userId)
            return Json(new { success = false, message = "Task not found" });

        var isDone = task.Status == "Done" || task.Status == "Completed";
        task.Status = isDone ? "To Do" : "Done";
        task.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();

        return Json(new { success = true, status = task.Status });
    }

    private static object TaskToJson(TaskItem task)
    {
        return new
        {
            task.Id,
            task.Title,
            task.Description,
            DueDate = task.DueDate.ToString("yyyy-MM-dd"),
            Status = NormalizeStatus(task.Status),
            task.Priority,
            CreatedAt = task.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            UpdatedAt = task.UpdatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ")
        };
    }
}
