# Disk Analyzer scanner

## Pipeline

The scanner runs outside the UI thread and traverses directories with an explicit stack.
It does not follow reparse points (including directory symbolic links), preventing cycles
and avoiding accidental traversal into mounted or linked trees.

For each regular file it reads metadata length and aggregates count and bytes by extension.
It does not open file contents. This keeps the first scan pass fast and avoids unnecessary
disk I/O.

## Error policy

Recoverable I/O, access, and security exceptions are recorded per path and scanning continues.
The result stores at most 1,000 issue details while preserving the total error count.
Cancellation is checked between directory entries and before each directory.

## Known limitations

- File sizes are logical lengths, not allocated on-disk cluster sizes.
- Hard links are counted once per encountered path and may therefore be double-counted.
- Reparse points are skipped rather than followed.
- Progress is reported after each directory is processed, not as a percentage because
  the total directory count is unknown until traversal completes.
- The first implementation does not persist scan results or support incremental rescans.
