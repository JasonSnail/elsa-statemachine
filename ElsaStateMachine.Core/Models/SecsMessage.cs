using System.Collections.Generic;

namespace ElsaStateMachine.Core.Models;

// A simplified representation of a SECS-II message
public class SecsMessage
{
    public int Stream { get; set; }
    public int Function { get; set; }
    public bool ReplyExpected { get; set; }
    
    // The root item of the body
    public SecsItem? Root { get; set; }
}

public class SecsItem
{
    public SecsFormat Format { get; set; }
    public object? Value { get; set; }
    public List<SecsItem> Items { get; set; } = [];
    
    public static SecsItem List(params SecsItem[] items) => new() { Format = SecsFormat.List, Items = [.. items] };
    public static SecsItem U4(uint value) => new() { Format = SecsFormat.U4, Value = value };
    public static SecsItem ASCII(string value) => new() { Format = SecsFormat.ASCII, Value = value };
}

public enum SecsFormat
{
    List,
    ASCII,
    U4,
    // Add others as needed
}
