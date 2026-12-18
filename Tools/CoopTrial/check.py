"""Audit per-client logs from three continuous ShiftRun rounds in one folder."""
from pathlib import Path
import re
import sys
from statistics import mean


def audit(directory, seats, assisted, wayfinding=False, home=False):
    clients = [(directory/f"{i}.log").read_text(encoding="utf-8") for i in range(seats)]
    for seat,log in enumerate(clients):
        assert "QA COMPLETE shifts=3" in log, f"unfinished seat {seat}"
        assert not re.search(r"Exception:|Shader error|Non-Legacy|QA disconnected|QA timeout|GUI Error|MOTION MISMATCH",log), seat
        assert log.count("SHIFT WIN ") == 3
        assert log.count("SHIFT LOBBY ") == 3
        if any("JOURNAL PASS " in other for other in clients):
            rows=re.findall(rf"^JOURNAL PASS seats={seats} records=7 assists=(\d+) losses=(\d+) links=(\d+)$",log,re.M)
            assert len(rows)==3,(seat,rows)
            if assisted:
                assert all(int(mask)==7 for _,_,mask in rows),(seat,rows)
            if seat==0:
                expected=rows
            else:
                assert rows==expected,(seat,rows,expected)
    if any("VOICE " in log for log in clients):
        for seat,log in enumerate(clients):
            peers=seats-(1 if seat==0 else 2)
            for lap in range(3):
                result=re.search(rf"^VOICE {lap} seat={seat} peers={peers} sent=(\d+)$",log,re.M)
                assert result and (int(result[1])>=40 if seat else int(result[1])==0)
            for name in ("voiceOff","voiceOn","voiceBands"):
                check_image(directory,seat,0,name)
        print(f"Verified {seats*3} voice memberships, sender counts and HUD frames")
    seeds=set()
    previous=None
    for lap in range(3):
        plans,results=set(),set()
        allocations=[]
        for seat,log in enumerate(clients):
            job=(seat+lap)%seats
            assert f"SHIFT BEGIN {lap} seat={seat} job={job} roster={seats}" in log
            plan=re.search(rf"PLAN {lap} seed=(\d+) targets=(\d+,\d+,\d+)",log)
            plans.add(plan.groups())
            outcome=re.search(rf"SHIFT WIN {lap} rescues=(\d+) roster={seats} seconds=(\d+) revision=(\d+)",log)
            results.add(outcome.groups())
            count=re.search(rf"SHIFT LOBBY {lap} roster={seats} memory=(\d+)",log)
            allocations.append(int(count[1])/1048576)
            if assisted:
                if job==0:
                    if home:
                        feeds,early=re.search(rf"^ESCORT {lap} feeds=(\d+) early=(True|False)",log,re.M).groups()
                        back,count,missing=re.search(rf"^TALLY {lap} returned=(\d+)/(\d+) missing=(.*)$",log,re.M).groups()
                        partial=lap==1 and seats>2
                        assert (early=="True")==partial and int(count)==seats
                        assert (int(back)<seats)==partial and bool(missing)==partial
                        assert partial or int(feeds)>=2
                        for shot in ["holding","escort","tally"]+([] if partial else ["allhome"]):
                            check_image(directory,seat,lap,f"{shot}{lap}")
                        print(f"Return {lap+1} operator {seat} feeds {feeds} back {back}/{count}")
                    assert f"CUT AND RELINK {lap}" in log
                    for i in range(3):
                        assert f"LINK {lap} panel={i+1} " in log
                        assert int(re.search(rf"READINGS {lap} panel={i+1} changes=(\d+)",log)[1])>=2
                        check_image(directory,seat,lap,f"repeat{i}")
                else:
                    for i in (range(3) if seats==2 else (job-1,)):
                        tile=plan[2].split(",")[i]
                        if wayfinding:
                            assert re.search(rf"^GUIDE {lap} choice={i} goal={tile} steps=[1-9]\d*$",log,re.M), (seat,lap,i)
                            check_image(directory,seat,lap,f"route{i}")
                        assert f"FIELD {lap} panel={i+1} tile={tile}" in log
                        check_image(directory,seat,lap,["adjusted","stable","hint"][i])
        assert len(plans)==len(results)==1
        seed,targets=plans.pop()
        rescues,seconds,revision=results.pop()
        assert int(rescues)==int(seats==8)
        if assisted:
            assert seed not in seeds
            seeds.add(seed)
            now=targets.split(",")
            if previous is not None:
                assert sum(x!=y for x,y in zip(previous,now))>=2,(previous,now)
            previous=now
        else:
            assert seed=="317493"
        print(f"{seats}P round {lap+1} seed {seed} targets {targets} win {seconds}s rev {revision} rescues {rescues} mean lobby {mean(allocations):.2f} MiB")
    if wayfinding:
        assert sum(log.count("GUIDE ") for log in clients)==9
        print("Verified 9 route destinations and corresponding HUD frames")
    print("PASS",directory.name)


def check_image(directory,seat,lap,kind):
    file=directory/f"{seat}-{lap}-{kind}-ui.jpg"
    assert file.stat().st_size>30000, f"blank or missing instrument frame {file}"


if __name__=="__main__":
    if len(sys.argv)!=4 or sys.argv[3] not in ("assisted","fixed","guided","home") or not __debug__:
        raise SystemExit("python check.py <directory> <seats> assisted|fixed|guided|home")
    audit(Path(sys.argv[1]),int(sys.argv[2]),sys.argv[3]!="fixed",sys.argv[3] in ("guided","home"),sys.argv[3]=="home")
