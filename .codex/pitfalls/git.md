---
paths: ["**/.gitattributes", "**/.gitignore"]
---

# Git

## LF will be replaced by CRLF

core.autocrlf=true and text rules write CRLF to the working tree and normalize LF in git. The warning does not mean the whole file changed. Check: `git ls-files --eol`; text blobs should be i/lf. Why there is no text=auto: [architecture.md](../decisions/architecture.md).

<a id="редактор-добавил-незапрошенные-изменения"></a>

## Editor added changes that were not requested

After import/restart/Play mode, Unity may rewrite ProjectSettings and scenes. Read the full git status and their diffs before committing. InputSystem_Actions lost from preloadedAssets: [unity-editor.md](unity-editor.md).

## Unity YAML whitespace

Unity writes a trailing space after empty serialized fields in assets and metadata. The `unity-yaml` attribute disables only `blank-at-eol` checks for these generated files; source files retain normal whitespace checks. Do not hand-edit live Unity assets just to change serializer formatting.
