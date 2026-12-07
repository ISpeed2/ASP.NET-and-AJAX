"""HTTP acceptance checks. Start dotnet run first; optional argument: base URL."""
import json
import sys
import http.client
import urllib.parse
import uuid

BASE = sys.argv[1] if len(sys.argv) > 1 else 'http://localhost:5055'
MAX = 5 * 1024 * 1024


def request(path, data=None, headers=None):
    url = urllib.parse.urlsplit(BASE)
    connection = http.client.HTTPConnection(url.hostname, url.port, timeout=15)
    try:
        try:
            connection.request('POST' if data is not None else 'GET', path, body=data, headers=headers or {})
        except BrokenPipeError:
            # A server may return a size error before the client finishes sending.
            pass
        response = connection.getresponse()
        return response.status, response.headers, response.read()
    finally:
        connection.close()


def upload(name, content, field='file'):
    boundary = 'smoke-' + uuid.uuid4().hex
    body = (f'--{boundary}\r\nContent-Disposition: form-data; name="{field}"; '
            f'filename="{name}"\r\nContent-Type: application/octet-stream\r\n\r\n').encode()
    body += content + f'\r\n--{boundary}--\r\n'.encode()
    return request('/api/files', body, {'Content-Type': f'multipart/form-data; boundary={boundary}'})


for extension, mime in [('jpg', 'image/jpeg'), ('PNG', 'image/png'), ('pdf', 'application/pdf')]:
    content = b'test payload\x00\xff\r\n'
    status, headers, body = upload('test.' + extension, content)
    assert status == 201, (status, body)
    metadata = json.loads(body)
    assert metadata['fileName'] == 'test.' + extension
    assert metadata['size'] == len(content)
    assert headers['Location'].endswith('/api/files/' + metadata['id'])
    status, headers, downloaded = request('/api/files/' + metadata['id'])
    assert status == 200 and downloaded == content
    assert headers['Content-Type'] == mime
    assert 'attachment' in headers['Content-Disposition']
    status, _, listing = request('/api/files')
    assert status == 200 and metadata in json.loads(listing)
print('PASS: upload, list, byte-for-byte download and MIME types')

status, _, body = upload('../../escape.pdf', b'path test')
assert status == 201 and json.loads(body)['fileName'] == 'escape.pdf'
status, _, body = upload('boundary.pdf', b'x' * MAX)
assert status == 201 and json.loads(body)['size'] == MAX
print('PASS: safe filename and exactly 5 MiB')

for name, content, field in [
    ('large.pdf', b'x' * (MAX + 1), 'file'),
    ('huge.pdf', b'x' * (7 * 1024 * 1024), 'file'),
    ('blocked.exe', b'blocked', 'file'),
    ('double.pdf.exe', b'blocked', 'file'),
    ('missing.pdf', b'data', 'wrong-field'),
]:
    status, _, body = upload(name, content, field)
    assert status == 400 and body, (name, status, body)
    json.loads(body)
    print('PASS: rejected', name, field)

assert request('/api/files/' + str(uuid.uuid4()))[0] == 404
assert request('/api/files/not-a-guid')[0] == 404
print('PASS: unknown and malformed IDs; all checks passed')
