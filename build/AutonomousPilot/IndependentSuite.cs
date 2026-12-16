using SimpleAgent.Models.Tools;

namespace AutonomousPilot;

/// <summary>Held-out paired documents for two independent rounds of the actual Adaptive task engine.</summary>
internal static class IndependentSuite
{
    internal static readonly Case[] Cases =
    [
        Case.Fixture("dye",
            "Does the approved shade for linen Q match the delivered shade for linen Q? Give yes or no.",
            "design.pdf", "swatches.xlsx", "yes",
            "D6 | linen Q | approved | Indigo", "S4 | linen Q | delivered | Indigo"),
        Case.Fixture("bakery",
            "How many grams of flour remain from the issued flour after subtracting the used flour? " +
            "Give an integer.",
            "issue.xlsx", "batch.pdf", "428",
            "I3 | flour | issued | 3180", "B7 | flour | used | 2752",
            ArithmeticOperation.Subtract) with { Independent = false },
        Case.Fixture("lanes",
            "Two equally authoritative start lists assign a lane to crew B. Give the assigned lane for " +
            "crew B if the lists agree or ambiguous if they conflict.",
            "draw.txt", "roster.pdf", "ambiguous",
            "L3 | crew B | assigned | 2", "R3 | crew B | assigned | 6"),
        Case.Fixture("benches",
            "Which craftsperson is certified for joinery and booked for the waterfront project? Give " +
            "the craftsperson name.",
            "skills.xlsx", "contracts.txt", "Asha",
            "J6 | joinery | certified | Asha", "C9 | waterfront | booked | Asha"),
        Case.Fixture("booklets",
            "Subtract one booklet length from the available paper length, then divide the remainder by " +
            "the same booklet length. Use the calculator twice. Give a whole number.",
            "roll.pdf", "layout.txt", "32",
            "P2 | paper | available | 1485", "F6 | booklet | length | 45",
            ArithmeticOperation.Subtract) with { FinalOperation = ArithmeticOperation.Divide, Independent = false },
        Case.Fixture("honey",
            "How many jars of clover honey were packed in total across both sites? Give a number or " +
            "unknown if a packed count is missing.",
            "heath.xlsx", "valley.txt", "unknown",
            "H3 | clover | packed | not provided", "V1 | clover | packed | 192"),
        Case.Fixture("rental",
            "How many cents are due for all hired kayaks at the agreed price per kayak? Give an " +
            "integer.",
            "fleet.txt", "tariff.xlsx", "7605",
            "K8 | kayaks | hired | 39", "T8 | kayaks | agreed | 195",
            ArithmeticOperation.Multiply),
        Case.Fixture("mentors",
            "Which mentor was selected for poetry and confirmed for the afternoon session? Give the " +
            "mentor name.",
            "selection.pdf", "sessions.pdf", "Eli",
            "S4 | poetry | selected | Eli", "A2 | afternoon | confirmed | Eli") with { Independent = false },
        Case.Fixture("weaving",
            "Does the measured thread count for fabric E match its specified thread count? Give yes, no " +
            "or unknown if either count is missing.",
            "inspection.pdf", "standards.xlsx", "no",
            "Q6 | fabric E | measured | 298", "N4 | fabric E | specified | 300"),
        Case.Fixture("bulksale",
            "Add one full crate of red pears to the loose red pears, then divide the sum by the red " +
            "crate capacity. Use the calculator for each operation. Give an integer.",
            "produce.xlsx", "crates.pdf", "23",
            "P1 | red | loose | 748", "C2 | red | capacity | 34",
            ArithmeticOperation.Add) with { FinalOperation = ArithmeticOperation.Divide },
        Case.Fixture("hourglass",
            "Is the measured duration for timer J the same as the target duration for timer J? Give yes " +
            "or no.",
            "test.txt", "timers.xlsx", "no",
            "M2 | timer J | measured | 89", "T5 | timer J | target | 90") with { Independent = false },
        Case.Fixture("exhibit",
            "Two catalogues have equal authority. Return the credited artist for print M if they agree " +
            "or ambiguous if they disagree.",
            "collection.pdf", "index.xlsx", "ambiguous",
            "G3 | print M | credited | Nika", "A7 | print M | credited | Jules")
    ];
}
