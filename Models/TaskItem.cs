using System.ComponentModel.DataAnnotations;

public class TaskItem
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a title")]
    public string Title { get; set; } = "";

    public string? Description { get; set; }

    [Required(ErrorMessage = "Please select a due date and time")]
    [DataType(DataType.DateTime)] // ensures date + time in forms
    public DateTime DueDate { get; set; }

    /// Low, Medium, High
    public string Priority { get; set; } = "Medium";

    /// To Do, In Progress, Done
    [Required]
    public string Status { get; set; } = "To Do";

    public string UserId { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}