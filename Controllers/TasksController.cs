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

        // Step 1: Get tasks for the current user
        var query = _context.Tasks.Where(t => t.UserId == userId);

        // Step 2: Filter by status if provided
        var tasks = query.AsEnumerable(); // in-memory for NormalizeStatus
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
            tasks = tasks.Where(t => NormalizeStatus(t.Status) == status);

        // Step 3: Apply due date sorting and priority ordering
        tasks = sort switch
        {
            "dueDate_desc" => tasks
                .OrderByDescending(t => t.DueDate)
                .ThenBy(t => MapPriorityWithSelectedFirst(t.Priority, priority)),

            _ => tasks // default ascending
                .OrderBy(t => t.DueDate)
                .ThenBy(t => MapPriorityWithSelectedFirst(t.Priority, priority)),
        };

        // Step 4: Convert to list and pass filters to the view
        var taskList = tasks.ToList();
        ViewBag.StatusFilter = status ?? "All";
        ViewBag.PriorityFilter = priority ?? "All";
        ViewBag.Sort = sort ?? "dueDate_asc";

        return View(taskList);
    }

    /// <summary>
    /// Maps priority to numbers: High=1, Medium=2, Low=3
    /// Moves selected priority to appear first while keeping the remaining order High→Medium→Low
    /// </summary>
    private static int MapPriorityWithSelectedFirst(string? taskPriority, string? selectedPriority)
    {
        // Map High, Medium, Low to 1,2,3
        int basePriority = taskPriority switch
        {
            "High" => 1,
            "Medium" => 2,
            "Low" => 3,
            _ => 4
        };

        if (string.IsNullOrEmpty(selectedPriority)) return basePriority;

        // If task matches selected priority, push it to the top by subtracting 10
        // This ensures selected priority comes first
        int selectedOffset = taskPriority == selectedPriority ? -10 : 0;

        return basePriority + selectedOffset;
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
