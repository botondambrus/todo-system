import React from 'react';
import { Box, Text, Badge, Flex, VStack } from '@chakra-ui/react';
import type { Todo } from '../api';

interface TodoItemProps {
    todo: Todo;
}

const TodoItem: React.FC<TodoItemProps> = ({ todo }) => {
    const getBadgeColor = (status: string) => {
        const normalized = status.toLowerCase();
        if (normalized === 'completed' || normalized === 'done') return 'green';
        if (normalized === 'inprogress' || normalized === 'in_progress' || normalized === 'processing') return 'blue';
        if (normalized === 'pending' || normalized === 'created') return 'yellow';
        return 'gray';
    };

    return (
        <Box
            p={6}
            bg="white"
            rounded="xl"
            shadow="md"
            borderWidth="1px"
            borderColor="gray.100"
            transition="all 0.2s"
            _hover={{ shadow: 'xl', transform: 'translateY(-2px)', borderColor: 'blue.200' }}
            display="flex"
            flexDirection="column"
            justifyContent="space-between"
            height="100%"
        >
            <VStack align="start" spacing={3} mb={4}>
                <Flex justify="space-between" width="full" align="start">
                    <Text fontWeight="bold" fontSize="xl" color="gray.800" noOfLines={2}>{todo.title}</Text>
                    <Badge colorScheme={getBadgeColor(todo.status)} fontSize="0.8em" px={2} py={1} borderRadius="full">
                        {todo.status}
                    </Badge>
                </Flex>
                <Text color="gray.600" fontSize="md" noOfLines={3}>{todo.description}</Text>

                <Flex align="center" width="full" pt={2}>
                    <Text fontSize="xs" fontWeight="bold" color="gray.400" textTransform="uppercase" letterSpacing="wide">
                        Assigned To:
                    </Text>
                    <Text fontSize="sm" ml={2} color="blue.600" fontWeight="medium">
                        {todo.assignedTo}
                    </Text>
                </Flex>
            </VStack>

            <Box borderTopWidth="1px" pt={4} mt="auto">
                <Flex justify="space-between" align="center">
                    <Text fontSize="sm" color="gray.500">Status:</Text>
                    <Badge colorScheme={getBadgeColor(todo.status)} variant="solid" fontSize="sm" px={3} py={1} borderRadius="full">
                        {todo.status.toUpperCase()}
                    </Badge>
                </Flex>
                <Text fontSize="xs" color="gray.400" mt={2} fontStyle="italic">
                    * Status updates are automated
                </Text>
            </Box>
        </Box>
    );
};

export default TodoItem;
