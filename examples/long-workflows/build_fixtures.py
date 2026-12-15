"""Rebuild the small, synthetic GAIA-style attachments using only the Python standard library."""

import json
from pathlib import Path
from zipfile import ZipFile, ZipInfo


def pack(name, entries):
    with ZipFile(Path(__file__).with_name(name), "w") as archive:
        for path, data in entries.items():
            text = data if isinstance(data, str) else json.dumps(data)
            archive.writestr(ZipInfo(path), text.encode("utf-8"))


pack("roster.zip", {
    "signed-release.txt": "March overnight duty: use revision B, station 14. Follow its shift reference.",
    "revision/A.csv": "station,shift\n14,S3\n",
    "revision/B.csv": "station,shift\n41,S3\n14,S8\n04,S2\n",
    "shifts/S2.txt": "Operator J7. Cancelled.",
    "shifts/S3.txt": "Operator J8. Standby only.",
    "shifts/S8.txt": ("Operator J2. Clock log L6. Both times are local to Europe/Berlin. "
                      "Break policy is assigned by operator grade."),
    "operators.csv": "code,surname,grade\nJ7,Hill,G1\nJ2,Vega,G3\nJ8,Roth,G2\n",
    "clocks/L5.json": {"duty": [{"status": "posted", "start": "2025-03-29T23:15", "end": "2025-03-30T06:00"}]},
    "clocks/L6.json": {"duty": [
        {"status": "void", "start": "2025-03-29T23:45", "end": "2025-03-30T05:30"},
        {"status": "posted", "start": "2025-03-30T00:45", "end": "2025-03-30T05:15"}]},
    "breaks.csv": "grade,unpaid_minutes\nG1,30\nG2,15\nG3,25\n",
})

pack("freight.zip", {
    "bulletin.txt": ("Use manifest D, cleared consignments only. Rank by total pieces across all cleared "
                     "lines per consignment. The largest total wins. Look up its slip in the register."),
    "manifests/C.csv": "id,state,pieces\nM42,cleared,200\n",
    "manifests/D.csv": ("id,state,pieces\nK17,cleared,8\nR19,cleared,12\nM42,held,80\n"
                        "K17,cleared,7\nM42,cleared,4\nR19,held,11\n"),
    "register.csv": "id,slip\nM42,A7\nK17,P3\nR19,P1\n",
    "slips/A7.txt": "Gross 200 lb, tare 10 lb. Card C.",
    "slips/P1.txt": "Gross 60 lb, tare 9 lb. Card A.",
    "slips/P3.txt": "Gross 46 lb including 6 lb of tare. Use rate card B.",
    "rates/A.txt": "Flat fee of 70 dollars.",
    "rates/B.txt": ("Bill net mass at 3.75 dollars per kilogram plus 8.50 dollars per consignment. "
                    "Use the international pound. Round the final charge only."),
    "rates/C.txt": "Flat fee of 80 dollars.",
})

pack("rebate.zip", {
    "circular.txt": ("Spring uses ledger R2. Sum posted sales by outlet, subtract approved refunds by outlet, "
                     "then pool the balances by branch using the directory. Include outlets without refunds. "
                     "Highest pooled balance wins. Follow the branch schedule code."),
    "ledgers/R1.csv": "outlet,state,amount\nO2,posted,9000\n",
    "ledgers/R2.csv": ("outlet,state,amount\nO1,posted,400\nO2,posted,790\nO3,posted,300\n"
                       "O1,posted,200\nO4,posted,810\nO2,void,500\n"),
    "refunds.json": {"audit": {"refunds": [
        {"outlet": "O1", "state": "approved", "amount": 20},
        {"outlet": "O1", "state": "approved", "amount": 40},
        {"outlet": "O3", "state": "pending", "amount": 90},
        {"outlet": "O2", "state": "approved", "amount": 15}]}},
    "directory.csv": "outlet,branch,schedule\nO1,Juniper,F\nO2,Oak,B\nO3,Juniper,F\nO4,Ash,H\n",
    "schedules/B.txt": "Award 12 percent of the balance.",
    "schedules/F.txt": "Award 6 credits for every full block of 60 balance units.",
    "schedules/H.txt": "Award 9 percent of the balance.",
})
