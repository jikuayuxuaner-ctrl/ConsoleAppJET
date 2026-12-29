namespace JET.Papers.Parts;

// 左に印を付け、中身の頭をそろえる。HTML の li にあたる
public sealed record Labeled(string Label, Part Body) : Part;
