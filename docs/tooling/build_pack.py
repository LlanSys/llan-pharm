from pathlib import Path
import json, re
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "docs" / "planning"
OUTPUT = ROOT / "output" / "documents"
TMP = ROOT / "tmp" / "documentation"
OUTPUT.mkdir(parents=True, exist_ok=True)
TMP.mkdir(parents=True, exist_ok=True)
FILES = sorted(SOURCE.glob("[0-9][0-9]-*.md"))

def field(paragraph, instruction):
    run=paragraph.add_run()
    begin=OxmlElement("w:fldChar"); begin.set(qn("w:fldCharType"),"begin")
    code=OxmlElement("w:instrText"); code.set(qn("xml:space"),"preserve"); code.text=instruction
    separate=OxmlElement("w:fldChar"); separate.set(qn("w:fldCharType"),"separate")
    text=OxmlElement("w:t"); text.text="Update field"
    end=OxmlElement("w:fldChar"); end.set(qn("w:fldCharType"),"end")
    for x in (begin,code,separate,text,end):run._r.append(x)

def hyperlink(paragraph, url):
    from docx.opc.constants import RELATIONSHIP_TYPE
    rid=paragraph.part.relate_to(url,RELATIONSHIP_TYPE.HYPERLINK,is_external=True)
    h=OxmlElement("w:hyperlink");h.set(qn("r:id"),rid)
    r=OxmlElement("w:r");pr=OxmlElement("w:rPr")
    color=OxmlElement("w:color");color.set(qn("w:val"),"1F4E79");pr.append(color);r.append(pr)
    from urllib.parse import urlsplit
    parsed=urlsplit(url)
    display=url if len(url)<85 else parsed.netloc+" / "+parsed.path.rstrip("/").split("/")[-1]
    t=OxmlElement("w:t");t.text=display;r.append(t);h.append(r);paragraph._p.append(h)

def inline(paragraph, text):
    for token in re.split(r"(https?://[^\s]+|\*\*[^*]+\*\*)",text):
        if not token:continue
        if token.startswith(("https://","http://")):hyperlink(paragraph,token)
        elif token.startswith("**"):paragraph.add_run(token[2:-2]).bold=True
        else:paragraph.add_run(token)

def shade(cell, fill):
    tcPr=cell._tc.get_or_add_tcPr()
    element=OxmlElement("w:shd");element.set(qn("w:fill"),fill);tcPr.append(element)

def table(doc, lines):
    rows=[[x.strip() for x in line.strip().strip("|").split("|")] for line in lines]
    rows=[row for row in rows if not all(re.fullmatch(r":?-+:?",x) for x in row)]
    n=len(rows[0])
    if any(len(row)!=n for row in rows):raise ValueError("Inconsistent table columns")
    widths={2:[2.0,4.85],3:[1.3,2.8,2.75],4:[1.35,1.4,2.55,1.55]}.get(n,[6.85/n]*n)
    if n==4 and rows[0][0]=="Requirement":widths=[1.35,.65,3.45,1.4]
    if n==3 and rows[0][0]=="ID":widths=[.7,4.0,2.15]
    tbl=doc.add_table(rows=0,cols=n);tbl.alignment=WD_TABLE_ALIGNMENT.CENTER;tbl.autofit=False
    for col,width in zip(tbl.columns,widths):col.width=Inches(width)
    pr=tbl._tbl.tblPr
    borders=OxmlElement("w:tblBorders")
    for name in ("top","left","bottom","right","insideH","insideV"):
        border=OxmlElement("w:"+name);border.set(qn("w:val"),"single");border.set(qn("w:sz"),"4");border.set(qn("w:color"),"D9D9D9");borders.append(border)
    pr.append(borders)
    margins=OxmlElement("w:tblCellMar")
    for name,val in (("top","75"),("bottom","75"),("left","90"),("right","90")):
        el=OxmlElement("w:"+name);el.set(qn("w:w"),val);el.set(qn("w:type"),"dxa");margins.append(el)
    pr.append(margins)
    for i,row in enumerate(rows):
        cells=tbl.add_row().cells
        trPr=tbl.rows[-1]._tr.get_or_add_trPr()
        no_split=OxmlElement("w:cantSplit");trPr.append(no_split)
        if i==0:
            repeat=OxmlElement("w:tblHeader");trPr.append(repeat)
        for j,value in enumerate(row):
            cell=cells[j];cell.width=Inches(widths[j]);cell.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
            shade(cell,"243746" if i==0 else ("F3F5F7" if i%2==0 else "FFFFFF"))
            p=cell.paragraphs[0];p.paragraph_format.space_after=Pt(1);p.paragraph_format.line_spacing=1.05
            if i==0 or (j==0 and len(value)<16):p.alignment=WD_ALIGN_PARAGRAPH.CENTER
            p.paragraph_format.keep_with_next=(i==0)
            inline(p,value)
            for run in p.runs:
                run.font.size=Pt(9)
                if i==0:run.bold=True;run.font.color.rgb=RGBColor(255,255,255)
    doc.add_paragraph().paragraph_format.space_after=Pt(1)

def build():
    doc=Document()
    section=doc.sections[0]
    section.page_width=Inches(8.2677);section.page_height=Inches(11.6929)
    section.top_margin=Inches(.65);section.bottom_margin=Inches(.65)
    section.left_margin=Inches(.7);section.right_margin=Inches(.7)
    section.header_distance=Inches(.25);section.footer_distance=Inches(.25)
    styles=doc.styles
    for name in ("Normal","Title","Subtitle","Heading 1","Heading 2","Heading 3","Heading 4"):
        st=styles[name];st.font.name="Calibri";st.font.color.rgb=RGBColor(0,0,0);st.font.underline=False;st.font.italic=False
    for style in styles:
        pr=style.element.find(qn("w:pPr"))
        if pr is not None:
            for border in list(pr.findall(qn("w:pBdr"))):pr.remove(border)
        rp=style.element.find(qn("w:rPr"))
        if rp is not None:
            for spacing in list(rp.findall(qn("w:spacing"))):rp.remove(spacing)
    normal=styles["Normal"];normal.font.size=Pt(10.5)
    normal.paragraph_format.space_after=Pt(5);normal.paragraph_format.line_spacing=1.08
    for name,size,before,after in (("Title",26,0,12),("Subtitle",12,0,12),("Heading 1",19,0,10),("Heading 2",13,12,6),("Heading 3",11,10,4),("Heading 4",10.5,8,3)):
        st=styles[name];st.font.size=Pt(size);st.font.bold=name!="Subtitle"
        st.paragraph_format.space_before=Pt(before);st.paragraph_format.space_after=Pt(after);st.paragraph_format.keep_with_next=True
    doc.core_properties.title="LlanPharm Requirements and Design"
    doc.core_properties.subject="Business requirements software requirements and initial system design"
    doc.core_properties.author="LlanSys";doc.core_properties.keywords="LlanPharm BRS SRS ISD offline PWA pharmacy chain"
    h=section.header.paragraphs[0];h.text="LlanPharm Requirements and Design"
    for r in h.runs:r.font.size=Pt(8)
    f=section.footer.paragraphs[0];f.alignment=WD_ALIGN_PARAGRAPH.RIGHT
    f.add_run("Version 0.1  |  Page ");field(f," PAGE ");f.add_run(" of ");field(f," NUMPAGES ")
    for r in f.runs:r.font.size=Pt(8)
    doc.add_paragraph("LlanPharm Requirements and Design",style="Title")
    doc.add_paragraph("Business requirements software requirements and initial system design",style="Subtitle")
    doc.add_paragraph("Version 0.1 | 29 November 2026 | For review")
    doc.add_paragraph("This pack specifies a multi-tenant SaaS for pharmacy chains with multiple branches and independently operating offline tills. Windows web and desktop PWA operation is the first certification target. The documents define scope behavior design and acceptance before StarterTemplate adoption.")
    doc.add_paragraph("Confirmed product decisions are distinguished from proposed architecture policies, numerical targets, and professional validation. No implementation, provider certification, hardware acceptance, or deployment is represented as complete.")
    doc.add_paragraph("The versionable Markdown documents in docs/planning are the source for this review copy. Requirement identifiers remain stable across revisions.")
    doc.add_paragraph("Document navigation",style="Heading 2")
    field(doc.add_paragraph(),r' TOC \o "1-1" \h \z ')
    doc.add_paragraph("Individual requirements are available through Word Navigation under Software Requirements Specification.")
    for file in FILES:
        doc.add_page_break()
        lines=file.read_text(encoding="utf-8").splitlines()
        i=0;in_req=False
        while i<len(lines):
            line=lines[i].strip()
            if not line:i+=1;continue
            if line.startswith("!["):
                match=re.fullmatch(r"!\[([^\]]*)\]\(([^)]+)\)",line)
                if not match:raise ValueError("Invalid figure")
                figure=(file.parent/match.group(2)).resolve()
                if not figure.is_relative_to(ROOT):raise ValueError("Figure outside workspace")
                doc.add_picture(str(figure),width=Inches(6.8))
                doc.paragraphs[-1].paragraph_format.keep_with_next=True
                caption=doc.add_paragraph(match.group(1))
                caption.paragraph_format.space_after=Pt(8)
                for run in caption.runs:run.font.size=Pt(9)
                i+=1
                continue
            if line.startswith("|"):
                batch=[]
                while i<len(lines) and lines[i].strip().startswith("|"):batch.append(lines[i]);i+=1
                table(doc,batch);continue
            if line.startswith("#"):
                match=re.match(r"^(#+)\s+(.*)$",line);level=min(len(match.group(1)),4);text=match.group(2)
                doc.add_paragraph(text,style="Heading "+str(level));in_req=level==3 and text.startswith("SRS ")
            else:
                p=doc.add_paragraph();inline(p,line)
                if in_req:p.paragraph_format.keep_with_next=not line.startswith("Acceptance AT-")
                if line.startswith(("Exercise:","Expected:")):p.paragraph_format.keep_with_next=True
                p.paragraph_format.widow_control=True
            i+=1
    upd=OxmlElement("w:updateFields");upd.set(qn("w:val"),"true");doc.settings.element.append(upd)
    target=OUTPUT/"LlanPharm-Requirements-and-Design-v0.1.docx";doc.save(target)
    print(json.dumps({"docx":str(target),"source_documents":len(FILES)},indent=2))
    return target

def validate():
    data=json.loads((SOURCE/"requirements.json").read_text(encoding="utf-8"))
    reqs=data["requirements"];all_text="\n".join(p.read_text(encoding="utf-8") for p in FILES)
    srs=(SOURCE/"02-SRS.md").read_text(encoding="utf-8");trace=(SOURCE/"08-Verification-and-Traceability.md").read_text(encoding="utf-8")
    brs=(SOURCE/"01-BRS.md").read_text(encoding="utf-8")
    errors=[]
    for name in ("id","test"):
        values=[q[name] for q in reqs]
        if len(values)!=len(set(values)):errors.append("Duplicate "+name)
    for q in reqs:
        if not q["acceptance"].strip():errors.append(q["id"]+" lacks acceptance")
        if q["id"] not in srs or q["test"] not in srs:errors.append(q["id"]+" missing in SRS")
        if q["id"] not in trace:errors.append(q["id"]+" missing in trace")
        if not (SOURCE/q["design"]).exists():errors.append(q["id"]+" missing design")
        if q["business"] not in brs:errors.append(q["id"]+" missing business parent")
        if q.get("decision") and q["decision"] not in all_text:errors.append(q["id"]+" missing decision")
    for scenario in data["scenarios"]:
        for ref in re.findall(r"SRS-[A-Z]+-\d+",scenario[3]):
            if ref not in {q["id"] for q in reqs}:errors.append("Unknown scenario ref "+ref)
    for p in FILES:
        if "\ufffd" in p.read_text(encoding="utf-8"):errors.append("Replacement glyph "+p.name)
    report={"version":"0.1","documents":len(FILES),"requirements":len(reqs),"business_requirements":18,"scenarios":len(data["scenarios"]),"errors":errors,"verification_status":"Documentation structure only; application tests unexecuted"}
    (TMP/"quality-report.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
    print(json.dumps(report,indent=2))
    if errors:raise SystemExit(1)

if __name__=="__main__":
    validate()
    build()
