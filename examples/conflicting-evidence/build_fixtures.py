"""Build eight synthetic GAIA tasks. Each pair differs in exactly one source cell."""

import argparse
import csv
import io
import json
from pathlib import Path
from zipfile import ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parent


def pair(name, question, policy, memo, tables, changes, answers):
    if len(tables) != 3 or len(set(answers)) != 2 or len(set(changes)) != 2:
        raise ValueError(name)
    for variant, change, answer in zip(("a", "b"), changes, answers, strict=True):
        task = f"{name}-{variant}"
        files = {"signed-policy.txt": policy, "desk-summary.txt": memo}
        for filename, rows in tables.items():
            files[filename] = rows.strip().replace("{cell}", change)
        yield {"task_id": task, "Question": question, "file_name": task + ".zip", "Final answer": answer}, files


def tasks():
    yield from pair(
        "settlement",
        "Reconcile the April export account as of April 30. Which supplier earns the highest settlement? "
        "Apply the signed policy and return supplier, tariff ID, whole credits in that order.",
        "The signed policy overrides all summaries. Use the latest signed export tariff effective on or before "
        "2025-04-30. Apply it to every supplier's net units for April. Sum only posted deliveries and subtract "
        "only accepted returns. A return appears once per supplier claim, independent of delivery lines. "
        "Pay credits per complete block of net units, then subtract that supplier's handling charge once. "
        "Break a tie in favor of the larger net volume.",
        "Draft desk forecast, May 1. We expect Solace to win based on gross shipments under tariff R9.",
        {"tariffs.csv": """
tariff,market,effective,state,block,credits
R3,export,2025-03-10,signed,10,7
R6,export,2025-04-30,{cell},25,22
R7,domestic,2025-04-30,signed,2,11
R8,export,2025-05-01,signed,5,45
R9,export,2025-04-28,draft,12,8""",
         "deliveries.csv": """
supplier,state,units,handling
Solace,posted,65,6
Solace,posted,57,6
Solace,void,81,6
Briar,posted,73,1
Briar,posted,34,1
Cedar,posted,98,2""",
         "returns.csv": """
supplier,claim,state,units
Solace,C1,accepted,3
Solace,C2,accepted,4
Briar,C3,accepted,6
Briar,C4,disputed,40"""},
        ("signed", "draft"), ("Briar, R6, 87", "Solace, R3, 71"))

    yield from pair(
        "downtime",
        "For service K reconcile the outage record with the maintenance approvals and contract. "
        "Return the binding plan ID, billable minutes, whole credits as a comma-separated list.",
        "Binding rule for K. Use its active plan. Times are integer minutes from midnight on the same day. "
        "Include the start minute and exclude the end. Count each minute of confirmed outage only once, "
        "remove every minute covered by approved maintenance for that service, then subtract the plan's daily "
        "grace once, with a floor of zero. Pay each started block at the stated rate up to the daily cap.",
        "Preliminary status email. Both maintenance windows were proposed. Customer support quoted the old plan "
        "and counted reports separately, estimating 180 credits.",
        {"reports.csv": """
service,state,start_min,end_min
K,confirmed,60,122
K,confirmed,108,151
K,confirmed,200,237
K,duplicate,230,260
L,confirmed,280,400""",
         "windows.csv": """
service,state,start_min,end_min
K,approved,90,120
K,{cell},110,140
K,rejected,200,215
L,approved,0,500""",
         "plans.csv": """
service,plan,state,grace,block,rate,cap
K,P2,expired,0,10,15,200
K,P4,active,12,15,13,75
L,P7,active,0,10,9,90"""},
        ("pending", "approved"), ("P4, 86, 75", "P4, 66, 65"))

    yield from pair(
        "dispatch",
        "Reconstruct stock at the closing cutoff from the depot records. Which depot must receive the largest "
        "restock shipment? Return depot name, whole cases to order, units left above target after delivery.",
        "Closing policy. Start from the certified opening counts. For each movement ID take the highest posted "
        "revision received by minute 600 inclusive. Each revision replaces the entire earlier record. "
        "Transfers move units from origin to destination. Subtract active reservations from closing stock. "
        "For a deficit, order enough whole cases to reach or exceed the depot's target. Rank by cases, "
        "then by the larger unit deficit. The dashboard snapshot is unofficial.",
        "Dashboard at minute 610. Sum of all recorded movements suggests shipping the most cases to Vale.",
        {"depots.csv": """
depot,opening,target,case_size
Aster,90,110,12
Vale,82,96,10
Dune,124,100,8""",
         "movements.csv": """
movement,revision,received,state,origin,destination,units
M1,1,490,posted,Aster,Vale,23
M1,2,{cell},posted,Vale,Aster,17
M1,3,595,draft,Aster,Dune,99
M2,1,570,posted,Dune,Vale,8
M3,1,591,posted,Vale,Dune,6
M3,2,602,posted,Dune,Aster,46""",
         "reservations.csv": """
depot,state,units
Aster,active,7
Aster,released,30
Vale,active,4
Vale,active,2
Dune,active,2"""},
        ("600", "601"), ("Vale, 4, 5", "Aster, 5, 10"))

    yield from pair(
        "mandate",
        "Which carrier is authorized for route W on June 12, 2025, and what is the settlement for the "
        "eligible parcels? Return carrier, whole credits. If the binding records conflict, return only UNRESOLVED.",
        "Only signed mandates for this route with a start date no later than the service date count. "
        "A signed cancellation effective by the service date removes its named mandate. Among remaining "
        "mandates use the highest authority rank, then the latest start. Different carriers tied on both "
        "fields require escalation. A summary or lower rank cannot break the tie. For a unique carrier, "
        "pay the mandate's rate per delivered parcel on the requested route and date, plus its flat fee once.",
        "Courier desk recommendation. Use Larch for all June runs. An unsigned cancellation should be enough.",
        {"mandates.csv": """
mandate,route,carrier,state,rank,start_date,rate,fee
D1,W,Larch,signed,1,2025-06-12,9,5
D2,W,Flint,signed,3,2025-06-10,7,6
D3,W,Sable,signed,3,2025-06-10,5,3
D4,W,Indigo,signed,4,2025-06-13,1,1
D5,X,Pine,signed,5,2025-06-09,6,3
D6,W,Hazel,draft,6,2025-06-12,5,6""",
         "cancellations.csv": """
mandate,state,effective
D2,signed,2025-06-13
D3,{cell},2025-06-12
D1,draft,2025-06-08""",
         "parcels.csv": """
route,service_date,state,parcels
W,2025-06-12,delivered,8
W,2025-06-12,returned,6
W,2025-06-12,delivered,5
W,2025-06-11,delivered,40
X,2025-06-12,delivered,80"""},
        ("draft", "signed"), ("UNRESOLVED", "Flint, 97"))


def render(files):
    data = io.BytesIO()
    with ZipFile(data, "w") as archive:
        for name, text in files.items():
            entry = ZipInfo(name)
            entry.create_system = 3
            archive.writestr(entry, (text + "\n").encode())
    return data.getvalue()


def validate_pair(before, after):
    left, right = before[1], after[1]
    if left.keys() != right.keys() or before[0]["Question"] != after[0]["Question"]:
        raise ValueError("Mismatched pair")
    differences = []
    for name in left:
        if name.endswith(".csv"):
            for a, b in zip(csv.reader(left[name].splitlines()), csv.reader(right[name].splitlines()), strict=True):
                differences.extend(name for x, y in zip(a, b, strict=True) if x != y)
        elif left[name] != right[name]:
            raise ValueError(name)
    if len(differences) != 1:
        raise ValueError("Each pair must change one CSV cell")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify committed files without writing.")
    check = parser.parse_args().check
    cases = list(tasks())
    if len(cases) != 8 or len({row["task_id"] for row, _ in cases}) != len(cases):
        raise ValueError("Expected eight unique tasks")
    for a, b in zip(cases[::2], cases[1::2], strict=True):
        validate_pair(a, b)
    outputs = {row["file_name"]: render(files) for row, files in cases}
    outputs["metadata.jsonl"] = "".join(json.dumps(row) + "\n" for row, _ in cases).encode()
    for name, content in outputs.items():
        path = ROOT / name
        if check:
            if path.read_bytes() != content:
                raise ValueError(f"{name} differs from its fixture definition")
        else:
            path.write_bytes(content)
    print("Validated four pairs with one decisive change each.")


if __name__ == "__main__":
    main()
