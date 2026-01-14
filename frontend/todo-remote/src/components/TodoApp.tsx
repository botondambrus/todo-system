import { useEffect, useState, useRef } from 'react';
import { Box, Button, Input, VStack, Heading, useToast, Textarea, SimpleGrid, Flex } from '@chakra-ui/react';
import { getTasks, createTask, exportTasksCsv, exportTasksJson, getStats, type Todo } from '../api';
import TodoItem from './TodoItem';
import * as signalR from '@microsoft/signalr';
import { Modal, ModalOverlay, ModalContent, ModalHeader, ModalBody, ModalCloseButton, useDisclosure, Stat, StatLabel, StatNumber, StatGroup } from '@chakra-ui/react';

const TodoApp = () => {
    const [tasks, setTasks] = useState<Todo[]>([]);
    const [title, setTitle] = useState('');
    const [description, setDescription] = useState('');
    const [assignedTo, setAssignedTo] = useState('admin');
    const [loading, setLoading] = useState(false);
    const toast = useToast({ position: 'top' });
    const connectionRef = useRef<signalR.HubConnection | null>(null);

    const fetchTasks = async () => {
        try {
            const data = await getTasks();
            setTasks(data);
        } catch (error) {
            console.error(error);
        }
    };

    useEffect(() => {
        fetchTasks();

        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/tasks")
            .withAutomaticReconnect()
            .build();

        connection.start()
            .then(() => {
                console.log('Connected to SignalR');
                connection.on('taskUpdated', (message: string | any) => {
                    console.log('Task updated:', message);
                    fetchTasks();

                    let title = "Unknown Task";
                    let status = "Updated";

                    try {
                        let payload = message;
                        if (typeof message === 'string') {
                            payload = JSON.parse(message);
                        }

                        if (payload && payload.title) title = payload.title;
                        if (payload && payload.status) status = payload.status;

                        let toastStatus: "info" | "success" | "warning" = "info";
                        if (status === 'Done') toastStatus = 'success';
                        else if (status === 'Processing') toastStatus = 'info';

                        toast({
                            title: `Task Update: ${status}`,
                            description: `Task "${title}" is now ${status}.`,
                            status: toastStatus,
                            duration: 5000,
                            isClosable: true,
                            position: 'top-right'
                        });
                    } catch (e) {
                        console.error("Failed to parse task update message", e);
                        toast({
                            title: 'Update Received',
                            description: `Task list refreshed. Status: ${status}`,
                            status: 'info',
                            duration: 3000,
                            isClosable: true,
                        });
                    }
                });
            })
            .catch((e: Error) => console.log('Connection failed: ', e));

        connectionRef.current = connection;

        return () => {
            connection.stop();
        };
    }, []);

    const handleCreate = async () => {
        if (!title) return;
        setLoading(true);
        try {
            await createTask({ title, description, assignedTo });
            setTitle('');
            setDescription('');
        } catch (error) {
            toast({ title: 'Error creating task', status: 'error' });
        } finally {
            setLoading(false);
        }
    };



    const { isOpen, onOpen, onClose } = useDisclosure();
    const [stats, setStats] = useState<any>(null);

    const handleShowStats = async () => {
        try {
            const data = await getStats();
            setStats(data);
            onOpen();
        } catch (e) {
            toast({ title: 'Could not fetch stats', status: 'error' });
        }
    };

    return (
        <>
            <Box width="100%" px={4} py={10}>
                <VStack spacing={12} align="stretch">

                    <Box bg="white" p={8} rounded="xl" shadow="lg" borderTop="4px solid" borderColor="purple.500">
                        <Flex justify="space-between" align="center" wrap="wrap" gap={4}>
                            <Heading size="md" color="gray.700">Data & Analytics</Heading>
                            <Flex gap={3}>
                                <Button size="sm" colorScheme="green" onClick={exportTasksCsv}>Export CSV</Button>
                                <Button size="sm" colorScheme="purple" onClick={exportTasksJson}>Export JSON</Button>
                                <Button size="sm" colorScheme="gray" onClick={handleShowStats}>View Stats</Button>
                            </Flex>
                        </Flex>
                    </Box>

                    <Box bg="white" p={8} rounded="xl" shadow="lg" borderTop="4px solid" borderColor="blue.400">
                        <Heading size="md" mb={6} color="gray.700">Create New Task</Heading>
                        <VStack spacing={5}>
                            <SimpleGrid columns={{ base: 1, md: 2 }} spacing={6} width="full">
                                <Box>
                                    <Input
                                        placeholder="Task Title"
                                        value={title}
                                        onChange={(e) => setTitle(e.target.value)}
                                        size="lg"
                                        bg="gray.50"
                                        border="none"
                                        _focus={{ bg: 'white', boxShadow: 'outline' }}
                                    />
                                </Box>
                                <Box>
                                    <Input
                                        placeholder="Assigned To (e.g. admin)"
                                        value={assignedTo}
                                        onChange={(e) => setAssignedTo(e.target.value)}
                                        size="lg"
                                        bg="gray.50"
                                        border="none"
                                        _focus={{ bg: 'white', boxShadow: 'outline' }}
                                    />
                                </Box>
                            </SimpleGrid>
                            <Textarea
                                placeholder="Task Description..."
                                value={description}
                                onChange={(e) => setDescription(e.target.value)}
                                size="lg"
                                bg="gray.50"
                                border="none"
                                _focus={{ bg: 'white', boxShadow: 'outline' }}
                                rows={3}
                            />
                            <Button
                                colorScheme="blue"
                                size="lg"
                                width="full"
                                onClick={handleCreate}
                                isLoading={loading}
                                loadingText="Creating..."
                                bg="blue.500"
                                _hover={{ bg: "blue.600" }}
                            >
                                Create Task
                            </Button>
                        </VStack>
                    </Box>

                    <Box>
                        <Heading size="lg" mb={6} color="gray.700">Active Tasks</Heading>
                        {tasks.length === 0 ? (
                            <Box textAlign="center" py={10} bg="gray.50" rounded="xl">
                                <Heading size="md" color="gray.400">No tasks found</Heading>
                            </Box>
                        ) : (
                            <SimpleGrid columns={{ base: 1, md: 2, lg: 3 }} spacing={6}>
                                {tasks.map(task => (
                                    <TodoItem key={task.id} todo={task} />
                                ))}
                            </SimpleGrid>
                        )}
                    </Box>
                </VStack>
            </Box>

            <Modal isOpen={isOpen} onClose={onClose} size="xl">
                <ModalOverlay />
                <ModalContent>
                    <ModalHeader>System Statistics</ModalHeader>
                    <ModalCloseButton />
                    <ModalBody pb={6}>
                        {stats && (
                            <StatGroup>
                                <Stat>
                                    <StatLabel>Total Tasks</StatLabel>
                                    <StatNumber>{stats.total}</StatNumber>
                                </Stat>
                                <Stat>
                                    <StatLabel>Completion Rate</StatLabel>
                                    <StatNumber>{(stats.completionRate * 100).toFixed(1)}%</StatNumber>
                                </Stat>
                                <Stat>
                                    <StatLabel>Oldest Task</StatLabel>
                                    <StatNumber fontSize="sm">{stats.oldestTask ? new Date(stats.oldestTask).toLocaleDateString() : 'N/A'}</StatNumber>
                                </Stat>
                            </StatGroup>
                        )}
                    </ModalBody>
                </ModalContent>
            </Modal>
        </>
    );
};

export default TodoApp;
