// Codex caches the first tools/list. Unity reconnects asynchronously after
// the stdio server starts, so an immediate empty result can last all session.
const { spawn } = require('node:child_process');
const { resolve } = require('node:path');
const { createInterface } = require('node:readline');

const root = resolve(__dirname, '../..');
const server = spawn(resolve(root, 'Library/mcp-server/win-x64/gamedev-mcp-server.exe'),
  process.argv.slice(2), { cwd: root, windowsHide: true, stdio: ['pipe', 'pipe', 'inherit'] });

const waiting = new Map();
const deadline = Date.now() + 40000;
const client = createInterface({ input: process.stdin });
const upstream = createInterface({ input: server.stdout });

client.on('line', line => {
  const request = JSON.parse(line);
  if (request.method === 'tools/list' && request.id != null && Date.now() < deadline)
    waiting.set(request.id, line);
  if (request.method === 'notifications/cancelled')
    waiting.delete(request.params?.requestId);
  server.stdin.write(line + '\n');
});

upstream.on('line', line => {
  const response = JSON.parse(line);
  const request = waiting.get(response.id);
  if (request && !response.method) {
    // Retry only discovery, never replay a tool invocation.
    if (response.result?.tools?.length === 0 && Date.now() < deadline) {
      setTimeout(() => {
        if (waiting.get(response.id) === request && server.stdin.writable)
          server.stdin.write(request + '\n');
      }, 750);
      return;
    }
    waiting.delete(response.id);
  }
  process.stdout.write(line + '\n');
});

client.on('close', () => {
  waiting.clear();
  server.stdin.end();
});
server.on('error', error => console.error(error.message));
server.on('close', code => {
  client.close();
  process.stdin.pause();
  process.exitCode = code ?? 1;
});
