# Idea: an AI assistant for drafting documents

This is a proposal only. Nothing in this repository implements it.

Editors often write new decision documents based on older ones from the same country. A retrieval-based assistant could help by finding relevant passages in existing PDF and DOCX files and suggesting a draft with citations. The Editor stays the author. The assistant never submits, approves or distributes anything.

```mermaid
flowchart LR
    Docs[Approved PDF / DOCX] --> Extract[Extract text + chunk]
    Extract --> Index[(Search index<br/>tagged by country)]
    Editor --> Assistant
    Assistant -->|same country rules as the API| Index
    Index --> Assistant
    Assistant --> LLM
    LLM -->|draft + citations| Editor
    Editor -->|reviewed document| API[Submission API]
```

## Indexing

Only approved documents go into the index. The text is extracted with its headings, tables and page numbers and split into chunks by section. Each chunk keeps its source document, version, country, page and classification. Search combines vector similarity with keyword matching, because codes and numbers matter in these documents. Azure AI Search would work; so would PostgreSQL with pgvector.

## Access control

The assistant uses the same user and country memberships as the API. Every search gets a mandatory country filter on the server, together with any source-level permission or classification rule. The client can't change or widen that filter. Citations open the source through the normal API, so permissions are checked again.

## Grounded drafts

The model gets the request and the retrieved passages and must answer only from them, citing the document, section and page. If the passages don't support an answer, it should say so instead of guessing. Citations make a draft easier to check, but they don't make it correct: a source can be outdated, and a model can still misquote it. The Editor reviews and edits everything before uploading it through the normal workflow.

## Security and privacy

Retrieved text is untrusted input and can contain instructions. The passages are kept clearly separated from the system instructions, and the assistant has no tools that change data. That limits what prompt injection can do. It can still distort a draft or pull in content the user can see but shouldn't reuse, which is another reason for human review.

What happens to prompts and outputs depends on the model provider, the contract and the configuration. Whether data is used for training, where it is processed and how long it is kept all need to be checked rather than assumed. Highly restricted documents can be left out of the index entirely.

## Measuring it

I would start with a set of example questions per country and check three things: whether the right passages come back, whether every statement in a draft is supported by its citation, and whether a search ever returns another country's data. Feedback from Editors on what they kept or rewrote would guide the tuning after that.
