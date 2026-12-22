namespace SkillSwap_Second_delieverable.Models
{
    // One time slot when a student is usually free (dbo.AvailabilitySlots).
    public class AvailabilitySlot
    {
        public int AvailabilitySlotId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Slot { get; set; } = string.Empty;
    }
}
