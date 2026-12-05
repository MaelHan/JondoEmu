#!/usr/bin/env python3
"""Read-only inventory of quest definitions and explicit authored completion references.
Absence from the two scanned files is not proof of a broken quest: general server
handlers can complete objectives without an authored binding. Never mutate the game.
"""
import argparse, csv, json, sqlite3
from collections import Counter, defaultdict
from pathlib import Path

def load(p):
    return json.loads(p.read_text(encoding="utf-8-sig"))
def write_csv(p, rows, fields):
    with p.open("w", encoding="utf-8-sig", newline="") as f:
        writer=csv.DictWriter(f, fieldnames=fields)
        writer.writeheader()
        writer.writerows(rows)
def ids(v):
    if type(v) is int:
        return [v]
    if isinstance(v, list):
        return [n for x in v for n in ids(x)]
    return []
def inventory(server, out):
    catalog_path=server/"datos"/"quests_3.6.10.10.json"
    d=load(catalog_path)
    quests={int(k):v for k,v in d["quests"].items()}
    steps={int(k):v for k,v in d["steps"].items()}
    objectives={int(k):v for k,v in d["objectives"].items()}
    rewards={int(k):v for k,v in d["rewards"].items()}
    bindings=load(server/"content"/"quests"/"objectives.json")["bindings"]
    dialogues=load(server/"content"/"npcs"/"dialogues.json")["dialogues"]
    starts=set()
    by_binding=defaultdict(list)
    by_dialogue=defaultdict(list)
    issues=[]
    synthetic_starts=set()
    def issue(kind, id, ref, detail):
        issues.append(dict(kind=kind,id=id,reference=ref,detail=detail))
    for quest_id,q in quests.items():
        for step in q.get("steps",[]):
            if step not in steps:
                issue("missing_step",quest_id,step,"Quest refers to absent step")
            elif steps[step].get("quest")!=quest_id:
                issue("step_owner_mismatch",quest_id,step,"Step belongs to another quest")
    for step,s in steps.items():
        for obj in s.get("objectives",[]):
            if obj not in objectives:
                issue("missing_objective",step,obj,"Step refers to absent objective")
            elif objectives[obj].get("step")!=step:
                issue("objective_owner_mismatch",step,obj,"Objective belongs to another step")
        for reward in s.get("rewards",[]):
            if reward not in rewards:
                issue("missing_reward",step,reward,"Step refers to absent reward")
    for i,b in enumerate(bindings):
        oid=b.get("objective")
        if type(oid) is int and oid < 0 and b.get("starts")==-oid and b.get("quest")==-oid and -oid in quests:
            # Intentional server-authored trigger for a quest with no NPC giver.
            synthetic_starts.add(-oid)
            starts.add(-oid)
            continue
        if oid not in objectives:
            issue("binding_unknown_objective",i,oid,"Binding references absent objective")
            continue
        owner=steps.get(objectives[oid].get("step"),{}).get("quest")
        if b.get("quest")!=owner:
            issue("binding_owner_mismatch",oid,b.get("quest"),f"Expected quest {owner}")
        by_binding[oid].append(b)
        for ref in b.get("afterObjectives",[]):
            if ref not in objectives: issue("binding_unknown_prerequisite",oid,ref,"Missing prerequisite objective")
    for row in dialogues:
        for line in row.get("lines",[]):
            for choice in line.get("choices",[]):
                for quest in ids(choice.get("startsQuest")):
                    if quest in quests: starts.add(quest)
                    else: issue("dialogue_unknown_quest",row.get("npc"),quest,"Explicit start refers to absent quest")
                for oid in ids(choice.get("completes"))+ids(choice.get("completesAll")):
                    if oid in objectives:
                        by_dialogue[oid].append((row.get("npc"),row.get("map"),choice.get("reply")))
                    else: issue("dialogue_unknown_objective",row.get("npc"),oid,"Explicit completion refers to absent objective")
    # Effect 30 is an explicit client-side completion reference. Cataloguing it avoids
    # treating item-triggered objectives as unimplemented merely because no script names them.
    by_item=defaultdict(list)
    missing_groups=[]
    dbpath=server/"bases"/"world.db"
    if dbpath.is_file():
        groups=set()
        for path in [server/"datos"/"random_drop_groups_3.6.10.11.json",server/"content"/"quests"/"loot_groups.json"]:
            if path.is_file():
                groups.update(g["id"] for g in load(path)["groups"])
        with sqlite3.connect(dbpath.as_uri()+"?mode=ro",uri=True) as db:
            effects={r[0]:(r[1],r[2]) for r in db.execute("SELECT Rid,EffectId,Value FROM ItemEffects WHERE EffectId IN (30,222)")}
            for item,raw in db.execute("SELECT Id,Data FROM ItemTemplates"):
                data=json.loads(raw)
                refs=[effects[e["rid"]] for e in data.get("possibleEffects",{}).get("Array",[]) if e.get("rid") in effects]
                for typ,value in refs:
                    if typ==30 and value in objectives:
                        by_item[value].append(item)
                    elif typ==222 and value not in groups:
                        missing_groups.append(dict(item=item,group=value,quest_objectives=";".join(str(v) for t,v in refs if t==30)))
    free={o for o,v in objectives.items() if not v.get("type")}
    unclassified=set(free)-set(by_binding)-set(by_dialogue)-set(by_item)
    quest_rows=[]
    missing_rows=[]
    for qid,q in sorted(quests.items()):
        sids=q.get("steps",[])
        oids=list(dict.fromkeys(o for s in sids for o in steps.get(s,{}).get("objectives",[]) if o in objectives))
        f=[o for o in oids if o in free]
        missing=[o for o in f if o in unclassified]
        quest_rows.append(dict(quest=qid,name_key=q.get("name"),category=q.get("category"),level=q.get("levelMin",0),steps=len(sids),objectives=len(oids),free_text=len(f),explicitly_bound=sum(o in by_binding for o in f),explicit_dialogue=sum(o in by_dialogue for o in f),item_effect_reference=sum(o in by_item for o in f),free_text_without_scanned_reference=len(missing),explicit_start=qid in starts))
        for oid in missing:
            obj=objectives[oid]
            missing_rows.append(dict(quest=qid,step=obj.get("step"),objective=oid,category=q.get("category"),level=q.get("levelMin",0),objective_data=json.dumps(obj,ensure_ascii=False,separators=(",",":"))))
    summary=dict(quests=len(quests),steps=len(steps),objectives=len(objectives),rewards=len(rewards),categories=len(d["categories"]),binding_rows=len(bindings),unique_bound_objectives=len(by_binding),dialogue_rows=len(dialogues),unique_dialogue_completions=len(by_dialogue),explicit_quest_starts=len(starts),synthetic_start_triggers=len(synthetic_starts),free_text_objectives=len(free),free_text_with_scanned_reference=len(free)-len(unclassified),free_text_without_scanned_reference=len(unclassified),quests_with_unclassified_free_text=sum(r["free_text_without_scanned_reference"]>0 for r in quest_rows),item_effect_objectives=len(by_item),missing_loot_group_items=len(missing_groups),reference_issues=len(issues),issue_types=dict(Counter(i["kind"] for i in issues)),limitation="No scanned reference does not mean broken. Generic handlers, other content files and full gameplay have not been evaluated by this audit.")
    out.mkdir(parents=True,exist_ok=True)
    (out/"summary.json").write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding="utf-8")
    write_csv(out/"quests.csv",quest_rows,list(quest_rows[0]))
    write_csv(out/"free-text-to-investigate.csv",missing_rows,["quest","step","objective","category","level","objective_data"])
    write_csv(out/"reference-issues.csv",issues,["kind","id","reference","detail"])
    write_csv(out/"item-objective-references.csv",[dict(objective=o,items=";".join(map(str,items))) for o,items in sorted(by_item.items())],["objective","items"])
    write_csv(out/"missing-loot-groups.csv",missing_groups,["item","group","quest_objectives"])
    print(json.dumps(summary,ensure_ascii=False,indent=2))
if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--server",type=Path,required=True)
    p.add_argument("--output",type=Path,required=True)
    args=p.parse_args()
    inventory(args.server,args.output)
