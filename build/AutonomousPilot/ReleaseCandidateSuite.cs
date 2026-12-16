using SimpleAgent.Models.Tools;

namespace AutonomousPilot;

/// <summary>Fresh paired documents for comparing all three execution strategies on the release candidate.</summary>
internal static class ReleaseCandidateSuite
{
    internal static readonly Case[] Cases =
    [
        Case.Fixture("facade",
            "Does the approved material for facade N match the installed material for facade N? Give " +
            "yes or no.",
            "specification.xlsx", "handover.pdf", "no",
            "F7 | facade N | approved | larch", "H4 | facade N | installed | cedar"),
        Case.Fixture("seeds",
            "How many packets of basil seeds remain after subtracting the dispatched packets from the " +
            "received packets? Give a whole number.",
            "intake.pdf", "outgoing.txt", "357",
            "R2 | basil | received | 864", "O8 | basil | dispatched | 507",
            ArithmeticOperation.Subtract) with { Independent = false },
        Case.Fixture("classes",
            "Two class lists have equal authority. Give the assigned tutor for cohort F if they agree " +
            "or ambiguous if they disagree.",
            "college.txt", "faculty.xlsx", "ambiguous",
            "C6 | cohort F | assigned | Keir", "T3 | cohort F | assigned | Alba"),
        Case.Fixture("soloists",
            "Which soloist was selected for cello and confirmed for the matinee? Give the soloist name.",
            "auditions.pdf", "cast.xlsx", "Sofia",
            "A7 | cello | selected | Sofia", "M6 | matinee | confirmed | Sofia"),
        Case.Fixture("garland",
            "Subtract one garland length from the available cord length, then divide the remainder by " +
            "the same garland length. Use the calculator twice. Give an integer.",
            "materials.txt", "template.xlsx", "28",
            "B7 | cord | available | 1392", "G7 | garland | length | 48",
            ArithmeticOperation.Subtract) with { FinalOperation = ArithmeticOperation.Divide, Independent = false },
        Case.Fixture("potatoes",
            "How many crates of graded potatoes are in the two depots in total? Give a number or " +
            "unknown if either quantity is missing.",
            "highland.pdf", "lowland.pdf", "unknown",
            "P7 | potatoes | graded | 86", "L1 | potatoes | graded | not recorded"),
        Case.Fixture("ceramics",
            "What is the total cost in cents of the shipped mugs at the agreed price per mug? Give an " +
            "integer.",
            "packinglist.xlsx", "pricing.pdf", "8880",
            "D1 | mugs | shipped | 74", "P8 | mugs | agreed | 120",
            ArithmeticOperation.Multiply),
        Case.Fixture("instructors",
            "Which instructor is qualified for orienteering and booked for the twilight session? Give " +
            "the instructor name.",
            "credentials.xlsx", "sessions.txt", "Ravi",
            "K7 | orienteering | qualified | Ravi", "S1 | twilight | booked | Ravi") with { Independent = false },
        Case.Fixture("residence",
            "Does the requested building for team Z match the assigned building for team Z? Give yes, " +
            "no or unknown if either building is missing.",
            "requests.xlsx", "housing.pdf", "yes",
            "R6 | team Z | requested | Maple", "H8 | team Z | assigned | Maple"),
        Case.Fixture("envelopes",
            "Add one full box of ivory envelopes to the loose ivory envelopes, then divide the sum by " +
            "the ivory box capacity. Use the calculator for each operation. Give a whole number.",
            "stationery.pdf", "boxes.txt", "17",
            "E8 | ivory | loose | 592", "B2 | ivory | capacity | 37",
            ArithmeticOperation.Add) with { FinalOperation = ArithmeticOperation.Divide },
        Case.Fixture("pipework",
            "Is the measured diameter of pipe J the same as the target diameter of pipe J? Give yes or " +
            "no.",
            "gauge.txt", "drawings.pdf", "yes",
            "M1 | pipe J | measured | 64", "D4 | pipe J | target | 64") with { Independent = false },
        Case.Fixture("harbour",
            "Two registers are equally authoritative. Give the registered owner of boat S if they agree " +
            "or ambiguous if they conflict.",
            "registry.pdf", "marina.xlsx", "ambiguous",
            "V3 | boat S | registered | Coral", "M7 | boat S | registered | Reef")
    ];
}
