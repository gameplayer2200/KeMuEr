# -*- coding: utf-8 -*-
import fitz
PDF = r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\ppt-shots\科目二项目汇报.pdf"
doc = fitz.open(PDF)
print("=== p1 全文 ===")
print(doc[0].get_text("text"))
print("=== p4 全文 ===")
print(doc[3].get_text("text"))
doc.close()
