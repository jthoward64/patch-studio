// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

// Runs on the host, for the app in its sandbox: mounter SOCKET PROGRAM [ARGUMENT...]
// starts fusermount3 with a socket made here, passes the device it opens on over SOCKET, and ends when the app closes its end, on which
// fusermount3 unmounts. AppArmor, as Ubuntu sets it up, keeps fusermount3 from a socket made in the sandbox.

#define _GNU_SOURCE
#include <errno.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/socket.h>
#include <sys/wait.h>
#include <unistd.h>

union control {
    struct cmsghdr header;
    char bytes[CMSG_SPACE(sizeof(int))];
};

static int receive(int socket)
{
    char data;
    union control control;
    struct iovec part = {&data, 1};
    struct msghdr message = {.msg_iov = &part, .msg_iovlen = 1, .msg_control = &control, .msg_controllen = sizeof control};
    ssize_t got;
    while ((got = recvmsg(socket, &message, MSG_CMSG_CLOEXEC)) < 0 && errno == EINTR) {
    }
    struct cmsghdr *header = got > 0 ? CMSG_FIRSTHDR(&message) : NULL;
    if (!header || header->cmsg_type != SCM_RIGHTS) {
        return -1;
    }
    int file;
    memcpy(&file, CMSG_DATA(header), sizeof file);
    return file;
}

static int pass(int socket, int file)
{
    char data = 0;
    union control control = {.header = {.cmsg_len = CMSG_LEN(sizeof file), .cmsg_level = SOL_SOCKET, .cmsg_type = SCM_RIGHTS}};
    struct iovec part = {&data, 1};
    struct msghdr message = {.msg_iov = &part, .msg_iovlen = 1, .msg_control = &control, .msg_controllen = sizeof control};
    memcpy(CMSG_DATA(&control.header), &file, sizeof file);
    ssize_t sent;
    while ((sent = sendmsg(socket, &message, MSG_NOSIGNAL)) < 0 && errno == EINTR) {
    }
    return sent < 0 ? -1 : 0;
}

static int failed(const char *what)
{
    fprintf(stderr, "%s: %s\n", what, strerror(errno));
    return 1;
}

int main(int count, char **arguments)
{
    if (count < 3) {
        fprintf(stderr, "usage: %s SOCKET PROGRAM [ARGUMENT...]\n", arguments[0]);
        return 2;
    }
    int app = atoi(arguments[1]);
    int pair[2];
    if (socketpair(AF_UNIX, SOCK_STREAM | SOCK_CLOEXEC, 0, pair)) {
        return failed("socketpair");
    }
    pid_t child = fork();
    if (child < 0) {
        return failed("fork");
    }
    if (child == 0) {
        close(app);
        char number[16];
        int given = dup(pair[1]);
        snprintf(number, sizeof number, "%d", given);
        setenv("_FUSE_COMMFD", number, 1);
        execvp(arguments[2], arguments + 2);
        _exit(failed(arguments[2]));
    }
    close(pair[1]);

    int device = receive(pair[0]);
    if (device < 0) {
        int status;
        waitpid(child, &status, 0);
        return 1;
    }
    if (pass(app, device)) {
        return failed("sendmsg");
    }
    close(device);

    char data;
    ssize_t got;
    while ((got = read(app, &data, 1)) > 0 || (got < 0 && errno == EINTR)) {
    }
    return 0;
}
