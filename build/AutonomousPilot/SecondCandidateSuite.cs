using SimpleAgent.Models.Tools;

namespace AutonomousPilot;

/// <summary>Fresh paired documents for comparing all three execution strategies on the second candidate.</summary>
internal static class SecondCandidateSuite
{
    internal static readonly Case[] Cases =
    [
        Case.Fixture("stage",
            "Does the requested lighting colour for stage B match the installed colour for stage B? " +
            "Give yes or no.",
            "brief.pdf", "rig.xlsx", "yes",
            "B7 | stage B | requested | violet", "R5 | stage B | installed | violet"),
        Case.Fixture("library",
            "How many large print books are left after subtracting the loaned books from the donated " +
            "books? Give a whole number.",
            "gifts.txt", "loans.pdf", "238",
            "G2 | large print | donated | 615", "L7 | large print | loaned | 377",
            ArithmeticOperation.Subtract) with { Independent = false },
        Case.Fixture("lodging",
            "Two schedules are equally authoritative. Give the assigned lodge for group S if they agree " +
            "or ambiguous if they conflict.",
            "camp.xlsx", "arrival.txt", "ambiguous",
            "C9 | group S | assigned | Elm", "A3 | group S | assigned | Rowan"),
        Case.Fixture("interpreters",
            "Which interpreter is accredited for Danish and confirmed for the evening panel? Give the " +
            "interpreter name.",
            "register.xlsx", "panels.pdf", "Otto",
            "D5 | Danish | accredited | Otto", "P8 | evening | confirmed | Otto"),
        Case.Fixture("fencing",
            "Subtract one panel length from the available mesh length, then divide the remainder by the " +
            "same panel length. Use the calculator twice. Give an integer.",
            "stock.pdf", "panels.xlsx", "25",
            "M4 | mesh | available | 1066", "P7 | panel | length | 41",
            ArithmeticOperation.Subtract) with { FinalOperation = ArithmeticOperation.Divide, Independent = false },
        Case.Fixture("tulips",
            "How many yellow tulips were planted across both gardens in total? Give a number or unknown " +
            "if a planted count is missing.",
            "park.txt", "terrace.pdf", "unknown",
            "P1 | yellow | planted | 347", "T4 | yellow | planted | unavailable"),
        Case.Fixture("coasters",
            "What is the total cost in cents of the delivered coasters at the agreed price per coaster? " +
            "Give an integer.",
            "shipment.pdf", "prices.txt", "6667",
            "D8 | coasters | delivered | 113", "R5 | coasters | agreed | 59",
            ArithmeticOperation.Multiply),
        Case.Fixture("climbing",
            "Which coach is certified for bouldering and booked for the weekend course? Give the coach " +
            "name.",
            "coaches.pdf", "courses.pdf", "Anya",
            "C1 | bouldering | certified | Anya", "W6 | weekend | booked | Anya") with { Independent = false },
        Case.Fixture("shelving",
            "Does the planned shelf for collection V match the actual shelf for collection V? Give yes, " +
            "no or unknown if either shelf is missing.",
            "catalogue.xlsx", "shelves.pdf", "no",
            "C1 | collection V | planned | North", "S8 | collection V | actual | West"),
        Case.Fixture("marbles",
            "Add one full bag of blue marbles to the loose blue marbles, then divide the sum by the " +
            "blue bag capacity. Use the calculator for each operation. Give a whole number.",
            "pieces.xlsx", "bags.txt", "22",
            "B4 | blue | loose | 567", "A2 | blue | capacity | 27",
            ArithmeticOperation.Add) with { FinalOperation = ArithmeticOperation.Divide },
        Case.Fixture("tracks",
            "Is the recorded duration of track G the same as the target duration of track G? Give yes " +
            "or no.",
            "timings.txt", "targets.xlsx", "no",
            "D8 | track G | recorded | 181", "T4 | track G | target | 184") with { Independent = false },
        Case.Fixture("journal",
            "Two directories have equal authority. Return the appointed editor of journal R if they " +
            "agree or ambiguous if they disagree.",
            "imprint.pdf", "board.xlsx", "ambiguous",
            "I2 | journal R | appointed | Ines", "B1 | journal R | appointed | Paolo")
    ];
}
