namespace AIMapVisualization.Models;

/// <param name="Label">Text such as "Near (0-2 km)".</param>
/// <param name="Code">Short symbol shown on markers so color is not the only cue.</param>
/// <param name="ColorHex">Marker fill color.</param>
public sealed record LegendItemModel(string Label, string Code, string ColorHex);
