namespace AIDispatchLoadPlanner.Models;

public enum PackageType { Standard, Express, Fragile, Heavy, Refrigerated }

public enum VehicleCapability { FragileHandling, HeavyLift, Refrigeration }

public enum VehicleStatus { Available, InService, Unavailable }

public enum CapacityState { Normal, NearCapacity, Review, Blocked }

public enum PlanState { SuggestedPlanReady, DispatcherModified, ReadyForApproval, Approved }

public enum AlertSeverity { Info, Warning, Blocking }

public enum AlertKind { Capacity, Timing, Route, Handling, Unassigned, FutureDispatchReason, Departure }

public enum AssignmentStatus { Assigned, FutureDispatch, Unassigned }

public enum AssignmentOrigin { AiSuggested, DispatcherModified }

public enum ExpressTiming { NotApplicable, OnTime, AtRisk, Late }

public enum IneligibilityReason { VehicleNotAvailable, RouteNotServed, MissingCapability, ExceedsVehicleMaximum }
